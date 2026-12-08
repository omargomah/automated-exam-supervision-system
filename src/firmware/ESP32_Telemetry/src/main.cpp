#include <Arduino.h>
#include <Network.h>
#include "config.h"
#include "wifi_manager.h"
#include "audio_telemetry.h"
#include "rf_ble_sniffer.h"
#include "telemetry_publisher.h"

// Timing tracker (TELEMETRY_INTERVAL_MS is defined in config.h)
unsigned long lastTelemetryRun = 0;

void setup() {
    Serial.begin(SERIAL_BAUD_RATE);
    delay(1000);

    Serial.println("\n=================================");
    Serial.println("  Anti-Cheat Supervision Node    ");
    Serial.println("  Status: Initializing...        ");
    Serial.println("=================================");

    initWiFi(WIFI_SSID, WIFI_PASS);
    initAudioSensor(I2S_WS_PIN, I2S_SCK_PIN, I2S_SD_PIN);
    startAudioMonitoringTask();
    //initRFSniffer(RF_PIN);
    initBLEScanner();
    initTelemetryPublisher();

    Serial.println();
    Serial.print("ESP32 Station MAC Address: ");
    Serial.println(WiFi.macAddress());
}

void loop() {
    // 1. Maintain Network Connection (must run frequently)
    handleWiFiReconnect(WIFI_SSID, WIFI_PASS);

    unsigned long currentMillis = millis();

    // 2. Run sensor scans and telemetry dispatch on a controlled interval
    if (currentMillis - lastTelemetryRun >= TELEMETRY_INTERVAL_MS) {
        lastTelemetryRun = currentMillis;

        Serial.println("[STATUS] Executing scheduled sensor scan cycle...");

        // Read Sensors
        AudioWindowStats audioStats = consumeAudioWindowStats();
        //float rfVoltage = readRFPeakVoltage(RF_PIN);
        int nearbyBLECount = scanBLEDevicesInProximity(BLE_SCAN_DURATION_S, BLE_RSSI_PROXIMITY_THRESHOLD);
        int suspiciousAPs = scanAndGetSuspiciousAPCount();

        Serial.printf("[AUDIO] 10s Peak: %.4f V | Floor: %.4f V | Thresh: %.4f V | Spikes: %u\n",
                      audioStats.peakRms, audioStats.noiseFloor, audioStats.currentThreshold, audioStats.anomalyCount);

        // Assemble Telemetry Payload matching Backend API Contract
        TelemetryData telemetry;
        telemetry.deviceId = DEVICE_ID;
        telemetry.hashKey = DEVICE_HASH_KEY;
        telemetry.soundLevel = audioStats.peakRms;
        telemetry.soundThreshold = audioStats.currentThreshold;
        telemetry.soundNoiseFloor = audioStats.noiseFloor;
        telemetry.acousticSpikeCount = audioStats.anomalyCount;
        telemetry.rfLevel = 0.0f; // Replace with rfVoltage once RF peak detector is re-enabled
        telemetry.bleDeviceCount = nearbyBLECount;
        telemetry.suspiciousApCount = suspiciousAPs;
        telemetry.wifiConnected = (WiFi.status() == WL_CONNECTED);
        telemetry.wifiRssi = telemetry.wifiConnected ? WiFi.RSSI() : 0;

        // Transmit Payload to ASP.NET Core API Gateway
        publishTelemetry(API_INGEST_ENDPOINT, telemetry);
    }

    // Small yield to feed the FreeRTOS task watchdog
    delay(50);
}