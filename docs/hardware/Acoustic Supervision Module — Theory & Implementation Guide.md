# Acoustic Supervision Module — Theoretical Background & Firmware Guide

This document explains the digital signal processing (DSP) theory, hardware driver architecture, FreeRTOS multitasking design, and tuning parameters behind the INMP441 acoustic detection module in the **ESP32 Anti-Cheat Supervision Node**.

---

## 1. Hardware Architecture & I2S Driver Choice

### Hardware Wiring (INMP441 MEMS Microphone)
The INMP441 is an omnidirectional digital MEMS microphone that outputs 24-bit pulse-code modulated (PCM) audio over the **I2S (Inter-IC Sound)** bus.

| INMP441 Pin | ESP32 GPIO | Function |
| :--- | :--- | :--- |
| **VDD** | `3.3V` | Power supply (Do **not** connect to 5V) |
| **GND** | `GND` | Common ground |
| **L/R** | `GND` | Selects Left I2S channel (`I2S_STD_SLOT_LEFT`) |
| **WS** | `GPIO 25` | Word Select / Left-Right Clock (LRCLK) |
| **SCK** | `GPIO 26` | Serial Bit Clock (BCLK) |
| **SD** | `GPIO 33` | Serial Data Output from mic to ESP32 |

> **Physical Placement Note:** The acoustic sensor port is the tiny circular hole on the **bottom** of the PCB (opposite the metal shield). Always mount the board vertically or with the port unobstructed facing the exam room.

### Why `ESP_I2S.h` (`driver_ng`) Instead of Legacy `driver/i2s.h`
Arduino-ESP32 Core 3.x (built on ESP-IDF v5) uses the modern `driver_ng` peripheral architecture for ADC/I2S hardware. Including the legacy `<driver/i2s.h>` header causes an immediate boot-time panic (`ADC: CONFLICT! driver_ng is not allowed to be used with the legacy driver`). Using `<ESP_I2S.h>` (`I2SClass`) ensures full compatibility with `analogRead()` (used by the RF detector) and Core 3.x memory partitions (`huge_app.csv`).

---

## 2. Digital Signal Processing (DSP) Pipeline

Raw audio in an exam hall contains heavy non-speech interference: footsteps, chair scrapes, HVAC rumble, and paper rustling. To isolate human speech and whispers without heavy CPU overhead, every 32 ms audio window (`512` samples at $f_s = 16,000\text{ Hz}$) passes through four mathematical stages:

### Stage 1: 24-Bit Normalization
The ESP32 receives each I2S sample as a 32-bit signed integer (`int32_t`), where the INMP441's 24-bit data is left-justified. Shifting right by 8 bits aligns the sign bit, and dividing by $2^{23}$ (`8388608.0`) normalizes the signal to $[-1.0, +1.0]$:

$$x[n] = \frac{\text{sample} \gg 8}{8388608.0}$$

### Stage 2: Digital Speech Bandpass Filter ($300\text{ Hz} - 4,200\text{ Hz}$)
* **Why $300\text{ Hz}$ High-Pass?** Footsteps, desk thumps, and AC hum live below $200\text{ Hz}$. Removing everything below $300\text{ Hz}$ eliminates structural vibration false alarms.
* **Why $4,200\text{ Hz}$ Low-Pass?** Standard telephone speech ends at $3,400\text{ Hz}$, but **whispers** lack vocal-cord vibration and rely on high-frequency turbulent consonants (*"s"*, *"f"*, *"sh"*, *"t"*) between $1\text{ kHz}$ and $4.2\text{ kHz}$. Setting the upper cutoff at $4,200\text{ Hz}$ preserves whisper clarity while cutting high-frequency electronic hiss and sharp paper crinkles.

We implement this using two cascaded first-order Infinite Impulse Response (IIR) filters:

1. **First-Order High-Pass Filter ($\alpha_{\text{hp}} = 0.895$ at $f_s = 16\text{ kHz}$):**
   $$y_{\text{hp}}[n] = \alpha_{\text{hp}} \cdot \left(y_{\text{hp}}[n-1] + x[n] - x[n-1]\right)$$
   where $\alpha_{\text{hp}} = \frac{1}{1 + \frac{2\pi f_c}{f_s}} \approx 0.895$ for $f_c = 300\text{ Hz}$.

2. **First-Order Low-Pass Filter ($\alpha_{\text{lp}} = 0.623$ at $f_s = 16\text{ kHz}$):**
   $$y_{\text{bp}}[n] = y_{\text{bp}}[n-1] + \alpha_{\text{lp}} \cdot \left(y_{\text{hp}}[n] - y_{\text{bp}}[n-1]\right)$$
   where $\alpha_{\text{lp}} = \frac{\frac{2\pi f_c}{f_s}}{1 + \frac{2\pi f_c}{f_s}} \approx 0.623$ for $f_c = 4,200\text{ Hz}$.

### Stage 3: Windowed RMS & Digital Gain
Over $N = 512$ filtered samples ($32\text{ ms}$), we compute the Root Mean Square (RMS) energy, map it to a $3.3\text{ V}$ reference scale, and apply `AUDIO_DIGITAL_GAIN` ($6.0\times$) so quiet whispers at 1.5–2 meters produce strong, readable values:

$$\text{RMS}_{\text{scaled}} = \text{constrain}\left( 3.3 \cdot G_{\text{digital}} \cdot \sqrt{\frac{1}{N} \sum_{n=0}^{N-1} y_{\text{bp}}[n]^2}, \; 0.0, \; 3.3 \right)$$

### Stage 4: Adaptive Noise-Floor Tracker (Asymmetric EMA + Freeze)
A static threshold fails when ambient room noise changes (e.g., an air conditioner turning on). Instead, the firmware continuously estimates the room's `ambientNoiseFloor` and places the trigger threshold a fixed margin above it:

$$\text{Threshold} = \max\left(\text{NoiseFloor} + \text{Margin}, \; \text{Threshold}_{\min}\right)$$

To prevent speech from corrupting the baseline estimate, two safeguards are used:
1. **Freeze-on-Anomaly:** Whenever $\text{RMS}_{\text{scaled}} > \text{Threshold}$, baseline adaptation pauses immediately so sustained whispering does not raise the threshold and mask itself.
2. **Asymmetric Exponential Moving Average (EMA):** During non-anomaly frames, the baseline adapts slowly upward ($\alpha_{\text{up}} = 0.01$) so soft speech onsets don't drag the threshold up, and decays faster downward ($\alpha_{\text{down}} = 0.08$) so sensitivity recovers quickly once the room returns to silence:

$$\text{NoiseFloor}_{\text{new}} = (1 - \alpha) \cdot \text{NoiseFloor}_{\text{old}} + \alpha \cdot \text{RMS}_{\text{scaled}}$$

---

## 3. Dual-Core FreeRTOS Concurrency Design

BLE proximity scanning (`scanBLEDevicesInProximity`) and Wi-Fi AP scanning (`scanAndGetSuspiciousAPCount`) take several seconds to execute on **Core 0**. If audio sampling ran sequentially inside `loop()`, the node would go deaf to whispers during every network scan.

To solve this, the firmware splits execution across both ESP32 CPU cores:

* **Core 1 (`AudioTask` in `audio_telemetry.cpp`):** Runs continuously every ~47 ms (`32 ms` sampling + `15 ms` yield), updating the bandpass filter, adaptive threshold, and tracking the **peak RMS** (`winPeakRms`) and **spike count** (`winAnomalyCount`) inside a critical section (`portMUX_TYPE`).
* **Core 0 (`loop()` in `main.cpp`):** Every `TELEMETRY_INTERVAL_MS`, atomically reads and resets the accumulated window statistics via `consumeAudioWindowStats()`, runs the BLE/Wi-Fi scans, and posts the combined JSON packet to the backend.

---

## 4. Fine-Tuning Cheat Sheet (`include/config.h`)

If you deploy the node in a larger auditorium or a noisier classroom, adjust these constants in `src/firmware/ESP32_Telemetry/include/config.h`:

| Parameter | Default | Effect of Increasing | Effect of Decreasing |
| :--- | :--- | :--- | :--- |
| `AUDIO_DIGITAL_GAIN` | `6.0f` | Increases pickup range for distant whispers; amplifies room noise equally. | Reduces range; prevents clipping in loud environments. |
| `AUDIO_DYNAMIC_MARGIN_V` | `0.035f` | Fewer false alarms from rustling/coughs; requires louder speech to trigger. | Catches softer whispers; higher risk of false triggers on ambient spikes. |
| `AUDIO_MIN_THRESHOLD_V` | `0.030f` | Raises the minimum trigger floor in dead-silent rooms. | Allows ultra-sensitive detection in quiet rooms. |
| `AUDIO_NOISE_ALPHA_UP` | `0.01f` | Threshold adapts faster to sudden background noise increases (e.g., projector fan). | Threshold resists rising during soft speech buildup. |
| `AUDIO_NOISE_ALPHA_DOWN` | `0.08f` | Threshold drops back to baseline faster after someone finishes speaking. | Threshold stays elevated longer after loud noises. |

---

## 5. How to Re-Enable Live Teleplot Graphs for Calibration

During normal operation, high-frequency serial plotting is disabled so the Serial Monitor stays readable for Wi-Fi/BLE/HTTP logs. To recalibrate thresholds visually in VS Code **Teleplot**:

1. Open `src/firmware/ESP32_Telemetry/src/audio_telemetry.cpp`.
2. Inside `audioTaskLoop()`, right after `portEXIT_CRITICAL(&audioMux);`, temporarily add:
   ```cpp
   Serial.printf(">audio_rms:%.4f\n>threshold:%.4f\n>noise_floor:%.4f\n>anomaly:%d\n",
                 rms, threshold, ambientNoiseFloor, anomaly ? 1 : 0);
   ```
3. Flash the firmware, open Teleplot (`COM6 @ 115200`), and overlay `audio_rms`, `threshold`, and `noise_floor` on a single chart to tune `AUDIO_DYNAMIC_MARGIN_V`.
4. Comment out the `Serial.printf` line again before final deployment.