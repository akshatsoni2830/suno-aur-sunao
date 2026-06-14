# 🔊 Suno Aur Sunao (MultiAudio Router)

A minimal, lightweight Windows desktop application that simultaneously routes system audio to multiple output devices.

**Play the same audio on your wired speakers and Bluetooth headphones at the same time** — no drivers, no configuration, no extra dependencies required.

## ⬇️ Download

Go to [**Releases**](https://github.com/akshatsoni2830/suno-aur-sunao/releases) and download **`MultiAudioRouter-Setup-v1.0.0.msi`**

Double-click → Install → Done. No .NET, no drivers, no extra downloads needed.

## ✨ Features

- **Multi-Device Output** — Select any combination of audio devices and hear audio through all of them simultaneously
- **Real-Time Routing** — Captures system audio via WASAPI loopback and routes with low latency
- **Profiles** — Save and load device combinations for quick reuse
- **Master Volume** — Control routing volume independently of Windows system volume
- **Hot-Swap Devices** — Add or remove devices during active routing without interruption
- **Dark Theme UI** — Clean, minimal interface that fits the Windows ecosystem
- **Zero Dependencies** — Self-contained, no .NET runtime installation needed

## 💻 System Requirements

- Windows 10 (Build 2004+) or Windows 11
- At least two audio output devices (one default + one to route to)
- ~60 MB disk space

## 🚀 How to Use

1. Launch **MultiAudio Router** from your desktop or Start Menu
2. Your default audio device already plays audio — it's shown in the list
3. Check the boxes next to the **additional** devices you want audio on
4. Click **▶ Play**
5. Audio now plays through all selected devices simultaneously

### Saving a Profile

1. Select your preferred devices
2. Type a name in the profile field (e.g., "Speakers + Headphones")
3. Click **Save** (or press Enter)
4. Load it anytime from the dropdown

## ⚠️ Important Notes

- The app captures audio from your **Windows default output device** and routes it to other devices
- Your default device already plays audio natively — the app routes to your *additional* devices
- Bluetooth devices add 100–300ms latency (hardware limitation, not a bug)
- If another app has exclusive mode on a device, this app can't use that device

## 🏗️ Building from Source

```bash
# Clone
git clone https://github.com/akshatsoni2830/suno-aur-sunao.git
cd suno-aur-sunao

# Build
dotnet build MultiAudioRouter.csproj

# Publish self-contained exe
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## 🛠️ Tech Stack

- **C# / .NET 9** with **WPF** (Windows Presentation Foundation)
- **NAudio** library for WASAPI loopback capture and multi-device output
- **MVVM** architecture pattern
- **WiX v5** for MSI installer
- Profiles stored as JSON in `%AppData%\MultiAudioRouter\`

## 📄 License

MIT
