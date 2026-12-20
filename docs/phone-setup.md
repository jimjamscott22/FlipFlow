# Using FlipFlow from your phone (same Wi-Fi)

FlipFlow runs on your PC. Your phone opens it in the browser over your home Wi-Fi, so you can photograph and enter items where the stuff is.

## 1. Start it so other devices can reach it

By default FlipFlow listens on this computer only. Tell it to listen on the network, and set a passcode so only you can use it.

**Windows (PowerShell)**

```powershell
$env:ASPNETCORE_URLS = "http://0.0.0.0:5000"
$env:Access__Passcode = "pick-something-you-will-remember"
.\run.ps1
```

**Linux / macOS**

```bash
ASPNETCORE_URLS=http://0.0.0.0:5000 Access__Passcode=pick-something ./run.sh
```

## 2. Find the PC's address

**Windows:** `Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.InterfaceAlias -notmatch 'Loopback|vEthernet' } | Select-Object InterfaceAlias, IPAddress`
Look for the Wi-Fi or Ethernet entry, usually `192.168.x.x` or `10.x.x.x`.

**Linux:** `hostname -I`  **macOS:** `ipconfig getifaddr en0`

## 3. Open it on the phone

On a phone connected to the same Wi-Fi, open `http://<that address>:5000` (for example `http://192.168.1.42:5000`). Enter the passcode once; the phone remembers it for 90 days. Add it to the home screen for one-tap access.

## 4. Windows Firewall

The first time, Windows may ask whether to allow `dotnet` on private networks. Choose **Private networks only**. If you missed the prompt and the phone cannot connect, add the rule yourself in an *administrator* PowerShell:

```powershell
New-NetFirewallRule -DisplayName "FlipFlow (private network)" -Direction Inbound `
  -Protocol TCP -LocalPort 5000 -Action Allow -Profile Private
```

Remove it later with `Remove-NetFirewallRule -DisplayName "FlipFlow (private network)"`. Make sure your Wi-Fi is set to the *Private* profile (`Get-NetConnectionProfile`).

## Troubleshooting

| Symptom | Likely cause |
| --- | --- |
| Phone times out | Firewall rule missing, phone on guest Wi-Fi or mobile data, or the PC's address changed (check it again). |
| "Site can't be reached" only on the phone | Router has client isolation on; turn it off or use the main network. |
| Photo upload fails with HEIC message | Set the iPhone camera to *Most Compatible* (Settings > Camera > Formats), or pick photos from the gallery, which converts them. |
| Photos look sideways | They should not; the server straightens them. Report it with the phone model. |

Use this only on a network you trust. It is plain HTTP, and the passcode is a convenience lock, not strong security.
