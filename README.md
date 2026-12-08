# ArmaFit web

Blazor WebAssembly (.NET 10) PWA for [ArmaFit API](../Armafit-API).

## Run

```bash
dotnet run --project ../Armafit-API/ArmaFit-API   # API on http://localhost:5087
dotnet run                                        # this app on http://localhost:5200
```

Demo accounts (password `Password123!`): `jonas@armafit.lt` (athlete), `tomas@armafit.lt` (trainer), `admin@armafit.lt` (admin).

The API address is in `wwwroot/appsettings.json`. The API only accepts browser calls from the origins in its
`Cors:Origins` setting, so add your address there if you host the app elsewhere.

## Publish (installable, offline app shell)

```bash
dotnet publish -c Release -o publish
```

Serve `publish/wwwroot` as static files with a fallback to `index.html`. The service worker is only active in a published build.

## Layout

| Path | Contents |
|---|---|
| `Api.cs` | API calls, session, token refresh |
| `Models.cs` | Response records and form classes with validation |
| `Pages/` | One file per screen |
| `Components/` | Modal, workout card, pager, alerts |
| `wwwroot/css/app.css` | All styling; one breakpoint at 768px |
