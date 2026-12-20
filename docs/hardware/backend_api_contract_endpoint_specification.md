# ESP32 Anti-Cheat Supervision Node — Backend API Specification

This document defines the HTTP `POST` ingestion contract, device authentication handshake (`deviceId` + `hashKey`), JSON payload schema, and backend adapter rules agreed upon between the ESP32 firmware and ASP.NET Core backend teams.

---

## 1. Communication & Endpoint Architecture

* **Protocol:** HTTP/1.1 (`POST`) — Single unified ingestion endpoint (no WebSockets/SignalR client or raw audio file streaming on the ESP32).
* **Route:** `/api/telemetry/ingest` *(configurable via `API_INGEST_ENDPOINT` in `config.h`)*
* **Content-Type:** `application/json`
* **Transmission Cadence:** Periodic telemetry every **10 seconds** (`TELEMETRY_INTERVAL_MS`), serving simultaneously as sensor telemetry and node heartbeat.
* **Expected Response:** `200 OK` or `201 Created`.

---

## 2. Authentication & Node Identity (`deviceId` + `hashKey`)

* **Static Provisioning:** Each ESP32 node is flashed with a unique `deviceId` (e.g., `"ESP32-NODE-01"`) and a pre-shared secret `hashKey` in `config.h`.
* **Validation:** The backend adapter verifies that `deviceId` exists and matches the expected `hashKey` before passing the payload to the alert handler.
* **Server-Side Enrichment:** The ESP32 does **not** send `classroomId` or `examSessionId`. The backend resolves which classroom and active exam session belong to `deviceId` via its own database mapping.

---

## 3. Unified JSON Telemetry Payload

Every 10-second cycle, the ESP32 sends a single consolidated JSON packet containing acoustic, RF, BLE, and Wi-Fi metrics:

```json
{
  "deviceId": "ESP32-NODE-01",
  "hashKey": "CHANGE_ME_SHARED_SECRET_HASH",
  "soundLevel": 0.0479,
  "soundThreshold": 0.0434,
  "soundNoiseFloor": 0.0084,
  "acousticSpikeCount": 1,
  "rfLevel": 0.0,
  "bleDeviceCount": 0,
  "suspiciousApCount": 0,
  "wifiRssi": -79
}
```

---

## 4. Field Reference & Data Types

| JSON Key | C# / SQL Type | Unit / Range | Description & Backend Adapter Usage |
| :--- | :--- | :--- | :--- |
| `deviceId` | `string` | e.g., `"ESP32-NODE-01"` | Unique hardware identifier of the ESP32 supervision node. |
| `hashKey` | `string` | Hex / Base64 token | Static shared secret burned into firmware to authenticate the node. |
| `soundLevel` | `float` / `double` | `0.0` – `3.3` (Scaled V) | Peak 300 Hz–4.2 kHz bandpass-filtered speech RMS energy recorded during the 10-second window. |
| `soundThreshold` | `float` / `double` | `0.03` – `3.3` (Scaled V) | Active adaptive threshold ($\text{NoiseFloor} + 0.035\text{ V}$) at the end of the window. |
| `soundNoiseFloor` | `float` / `double` | `0.0` – `3.3` (Scaled V) | Rolling ambient room noise baseline tracked by the node. |
| `acousticSpikeCount` | `int` | `0` – `300` | Number of 32 ms frames in the window that exceeded `soundThreshold`. |
| `rfLevel` | `float` / `double` | `0.0` – `3.3` (V) | Analog RF detector peak voltage (`0.0` while disabled during initial testing). |
| `bleDeviceCount` | `int` | $\ge 0$ | Count of nearby BLE devices detected above the proximity RSSI threshold. |
| `suspiciousApCount` | `int` | $\ge 0$ | Count of rogue Wi-Fi hotspots / mobile tethering APs detected. |
| `wifiRssi` | `int` | `-100` to `0` (dBm) | Node's Wi-Fi signal strength for connection health diagnostics. |

---

## 5. Backend Adapter Classification & Alerting Guidelines

1. **Timestamping:** Stamp incoming records with `DateTime.UtcNow` upon receipt at the endpoint.
2. **Deriving `alertType` & `confidenceScore` in the Adapter:**
   * **Acoustic Alert:** Trigger when `acousticSpikeCount > 0` (or `soundLevel > soundThreshold`). Confidence increases proportionally with `(soundLevel / soundThreshold)` and `acousticSpikeCount`.
   * **BLE Proximity Alert:** Trigger when `bleDeviceCount > 0`.
   * **Rogue Hotspot Alert:** Trigger when `suspiciousApCount > 0`.
   * **RF Burst Alert:** Trigger when `rfLevel` exceeds the configured RF baseline.
   * **Multi-Sensor Escalation (High Confidence):** If two or more modalities trigger simultaneously (e.g., `acousticSpikeCount > 0` AND `bleDeviceCount > 0`), classify as a high-confidence covert communication alert.