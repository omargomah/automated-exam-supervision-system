#include "audio_telemetry.h"
#include "config.h"
#include <math.h>

#define I2S_SAMPLE_RATE 16000
#define HP_ALPHA        0.895f  // ~300 Hz high-pass (blocks footsteps, desk thumps, AC hum)
#define LP_ALPHA        0.623f  // ~4200 Hz low-pass (keeps whisper fricatives, cuts paper rustle)

static I2SClass i2sMic;
static bool i2sReady = false;
static portMUX_TYPE audioMux = portMUX_INITIALIZER_UNLOCKED;

static float hpPrevIn = 0.0f, hpPrevOut = 0.0f;
static float lpPrevOut = 0.0f;
static float ambientNoiseFloor = 0.01f;

// Shared accumulators across the 10-second telemetry window
static float winPeakRms = 0.0f;
static float winLatestRms = 0.0f;
static uint16_t winAnomalyCount = 0;

static float readFilteredRmsWindow() {
    if (!i2sReady) return -1.0f;

    double sumSquares = 0.0;
    int count = 0;

    for (int i = 0; i < 512; i++) {
        if (i2sMic.available()) {
            int32_t sample = i2sMic.read();
            float x = (float)(sample >> 8) / 8388608.0f;

            float hpOut = HP_ALPHA * (hpPrevOut + x - hpPrevIn);
            hpPrevIn = x;
            hpPrevOut = hpOut;

            float bpOut = lpPrevOut + LP_ALPHA * (hpOut - lpPrevOut);
            lpPrevOut = bpOut;

            sumSquares += (double)bpOut * (double)bpOut;
            count++;
        }
    }

    if (count == 0) return -1.0f;
    float rawRms = sqrt(sumSquares / count) * 3.3f;
    return constrain(rawRms * AUDIO_DIGITAL_GAIN, 0.0f, 3.3f);
}

static void audioTaskLoop(void *pvParameters) {
    while (true) {
        float rms = readFilteredRmsWindow();
        if (rms >= 0.0f) {
            float threshold = max(ambientNoiseFloor + AUDIO_DYNAMIC_MARGIN_V, AUDIO_MIN_THRESHOLD_V);
            bool anomaly = rms > threshold;

            if (!anomaly) {
                float alpha = (rms > ambientNoiseFloor) ? AUDIO_NOISE_ALPHA_UP : AUDIO_NOISE_ALPHA_DOWN;
                ambientNoiseFloor = (1.0f - alpha) * ambientNoiseFloor + (alpha * rms);
            }

            portENTER_CRITICAL(&audioMux);
            winLatestRms = rms;
            if (rms > winPeakRms) winPeakRms = rms;
            if (anomaly) winAnomalyCount++;
            portEXIT_CRITICAL(&audioMux);
        }
        vTaskDelay(pdMS_TO_TICKS(15));
    }
}

void initAudioSensor(int wsPin, int sckPin, int sdPin) {
    i2sMic.setPins(sckPin, wsPin, -1, sdPin);

    if (!i2sMic.begin(I2S_MODE_STD, I2S_SAMPLE_RATE, I2S_DATA_BIT_WIDTH_32BIT, I2S_SLOT_MODE_MONO, I2S_STD_SLOT_LEFT)) {
        Serial.println("[Audio-I2S] INMP441 init failed!");
        i2sReady = false;
        return;
    }
    i2sReady = true;

    // Wait for INMP441 internal DC-blocking filter to settle before calibrating
    delay(700);
    for (int i = 0; i < 10; i++) readFilteredRmsWindow();

    double sum = 0.0;
    int valid = 0;
    for (int i = 0; i < 30; i++) {
        float val = readFilteredRmsWindow();
        if (val >= 0.0f) {
            sum += val;
            valid++;
        }
        delay(10);
    }
    if (valid > 0) ambientNoiseFloor = sum / valid;

    Serial.printf("[Audio-I2S] Bandpass ready. Baseline noise floor: %.4f V\n", ambientNoiseFloor);
}

void startAudioMonitoringTask() {
    if (!i2sReady) return;
    // Pin continuous audio processing to Core 1 so Core 0 Wi-Fi/BLE scans never drop whispers
    xTaskCreatePinnedToCore(audioTaskLoop, "AudioTask", 4096, NULL, 2, NULL, 1);
}

float getDynamicAudioThreshold() {
    return max(ambientNoiseFloor + AUDIO_DYNAMIC_MARGIN_V, AUDIO_MIN_THRESHOLD_V);
}

AudioWindowStats consumeAudioWindowStats() {
    AudioWindowStats stats;
    portENTER_CRITICAL(&audioMux);
    stats.peakRms = winPeakRms;
    stats.latestRms = winLatestRms;
    stats.anomalyCount = winAnomalyCount;
    stats.anomalyDetected = (winAnomalyCount > 0);
    stats.noiseFloor = ambientNoiseFloor;
    stats.currentThreshold = getDynamicAudioThreshold();

    // Reset window accumulators for the next 10-second interval
    winPeakRms = 0.0f;
    winAnomalyCount = 0;
    portEXIT_CRITICAL(&audioMux);
    return stats;
}