#ifndef AUDIO_TELEMETRY_H
#define AUDIO_TELEMETRY_H

#include <Arduino.h>
#include <ESP_I2S.h>

struct AudioWindowStats {
    float peakRms;
    float latestRms;
    float currentThreshold;
    float noiseFloor;
    uint16_t anomalyCount;
    bool anomalyDetected;
};

void initAudioSensor(int wsPin, int sckPin, int sdPin);
void startAudioMonitoringTask();
AudioWindowStats consumeAudioWindowStats();
float getDynamicAudioThreshold();

#endif // AUDIO_TELEMETRY_H