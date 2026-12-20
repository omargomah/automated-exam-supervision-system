#include <WiFi.h>
#include <HTTPClient.h>
#include "telemetry_publisher.h"

void initTelemetryPublisher() {
    Serial.println("[Telemetry] Publisher initialized.");
}

bool publishTelemetry(const char* apiEndpoint, const TelemetryData& data) {
    if (WiFi.status() != WL_CONNECTED) {
        Serial.println("[Telemetry] Error: Cannot publish payload, Wi-Fi not connected.");
        return false;
    }

    // Allocate JSON document buffer (512 bytes safely fits all 11 fields)
    StaticJsonDocument<512> doc;
    doc["deviceId"] = data.deviceId;
    doc["hashKey"] = data.hashKey;
    doc["soundLevel"] = data.soundLevel;
    doc["soundThreshold"] = data.soundThreshold;
    doc["soundNoiseFloor"] = data.soundNoiseFloor;
    doc["acousticSpikeCount"] = data.acousticSpikeCount;
    doc["rfLevel"] = data.rfLevel;
    doc["bleDeviceCount"] = data.bleDeviceCount;
    doc["suspiciousApCount"] = data.suspiciousApCount;
    doc["wifiConnected"] = data.wifiConnected;
    doc["wifiRssi"] = data.wifiRssi;

    String jsonPayload;
    serializeJson(doc, jsonPayload);

    WiFiClientSecure secureClient;
    secureClient.setInsecure(); // Bypass TLS cert verification for local dev environment

    HTTPClient http;
    if (!http.begin(secureClient, apiEndpoint)) {
        Serial.println("[Telemetry] Failed to initialize HTTP client.");
        return false;
    }

    http.addHeader("Content-Type", "application/json");

    Serial.println("[Telemetry] Transmitting payload: " + jsonPayload);
    int httpResponseCode = http.POST(jsonPayload);

    bool success = false;
    if (httpResponseCode > 0) {
        Serial.printf("[Telemetry] Server Response Code: %d\n", httpResponseCode);
        if (httpResponseCode == 200 || httpResponseCode == 201) {
            success = true;
        }
    } else {
        Serial.printf("[Telemetry] POST Request Failed! Error: %s\n", http.errorToString(httpResponseCode).c_str());
    }

    http.end();
    return success;
}