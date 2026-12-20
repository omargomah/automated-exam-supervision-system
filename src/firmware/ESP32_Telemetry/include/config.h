#ifndef CONFIG_H
#define CONFIG_H

// Serial & Timing
#define SERIAL_BAUD_RATE        115200
#define TELEMETRY_INTERVAL_MS   5000   // 5-second reporting cycle

// Wi-Fi Credentials (Replace with exam hall AP details for field deployment)
#define WIFI_SSID "Panda"    // my wifi is panda, please dont hack me
#define WIFI_PASS "jca16590" // :(

// Node Authentication & Identity (Must match Backend DB)
#define DEVICE_ID               "ESP32-NODE-01"
#define DEVICE_HASH_KEY         "CHANGE_ME_TO_BACKEND_SECRET_KEY"

// Backend API Endpoint (Keep your existing URL)
#define API_INGEST_ENDPOINT     "http://YOUR_SERVER_IP:5000/api/telemetry/ingest"

// Acoustic Telemetry (INMP441 I2S + 300Hz-4.2kHz Speech Bandpass)
#define I2S_WS_PIN              25
#define I2S_SCK_PIN             26
#define I2S_SD_PIN              33
#define AUDIO_DIGITAL_GAIN      6.0f
#define AUDIO_NOISE_ALPHA_UP    0.01f   // Slow rise so soft speech onset doesn't pull threshold up
#define AUDIO_NOISE_ALPHA_DOWN  0.08f   // Faster decay back to quiet room floor after speech stops
#define AUDIO_DYNAMIC_MARGIN_V  0.035f
#define AUDIO_MIN_THRESHOLD_V   0.030f

// RF & BLE Sniffer Settings
#define BLE_SCAN_DURATION_S 1
#define BLE_RSSI_PROXIMITY_THRESHOLD -80 // dBm cutoff for desk/room radius
#define WIFI_RSSI_PROXIMITY_THRESHOLD -80
#define RF_SPIKE_THRESHOLD_V 2.0         // Volts cutoff for suspicious RF energy

#endif // CONFIG_H
