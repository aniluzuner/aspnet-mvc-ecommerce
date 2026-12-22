# E2E ve API testleri (Playwright + NUnit)

Gereksinimler: .NET 8 SDK, çalışan uygulama ve ürün verisi olan bir test veritabanı.
Testler yeni müşteri/satıcı kaydı oluşturur; gerçek veride çalıştırmayın.

```powershell
dotnet build
powershell -ExecutionPolicy Bypass -File bin\Debug\net8.0\playwright.ps1 install chromium
dotnet test --filter "TestCategory!=KnownBug"   # temel testler
dotnet test --filter "TestCategory=KnownBug"    # bilinen hataları gösteren testler
```

Uygulama farklı adresteyse: `$env:BASE_URL="https://localhost:PORT"`
