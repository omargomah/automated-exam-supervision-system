#ifndef TELEMETRY_PUBLISHER_H
#define TELEMETRY_PUBLISHER_H

#include <Arduino.h>
#include <HTTPClient.h>
#include <WiFiClientSecure.h>
#include <ArduinoJson.h>

struct TelemetryData {
    const char* deviceId;
    const char* hashKey;
    float soundLevel;
    float soundThreshold;
    float soundNoiseFloor;
    uint16_t acousticSpikeCount;
    float rfLevel;
    int bleDeviceCount;
    int suspiciousApCount;
    bool wifiConnected;
    int wifiRssi;
};

void initTelemetryPublisher();
bool publishTelemetry(const char* apiEndpoint, const TelemetryData& data);

#endif // TELEMETRY_PUBLISHER_H