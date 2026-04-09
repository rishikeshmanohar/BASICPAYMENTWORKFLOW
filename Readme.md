# Basic Payment Workflow (Clover Sandbox)

## Overview
- ASP.NET Core Web API prototype for Clover sandbox checkout flow.
- Frontend supports checkout and payment status lookup by payment ID.
- API testing was done with Postman (not Swagger).

## Features
- OAuth callback endpoint exchanges auth code and saves token to `token.json`.
- Checkout flow: create order -> add line item -> create payment.
- Payment status endpoint by payment ID.
- Transaction logs are written to `Logs/`.
- Amount is entered in dollars and converted to cents before Clover API calls.

## Tech Stack
- .NET 8 / C#
- ASP.NET Core Web API
- HTML/CSS/JavaScript frontend (`wwwroot/index.html`)

## Prerequisites
- .NET 8 SDK
- Clover sandbox account with app credentials

## Configure Credentials
Set these environment variables (recommended):
```powershell
$env:CLOVER_CLIENT_ID="your_client_id"
$env:CLOVER_CLIENT_SECRET="your_client_secret"
$env:CLOVER_MERCHANT_ID="your_merchant_id"
$env:CLOVER_REDIRECT_URI="http://localhost:5000/auth/callback"
$env:CLOVER_TOKEN_URL="https://sandbox.dev.clover.com/oauth/token"
$env:CLOVER_BASE_URL="https://sandbox.dev.clover.com/v3"
$env:CLOVER_ACCESS_TOKEN="optional_fallback_access_token"
```
You can use `appsettings.json` as fallback config, but env vars are preferred.

## Run
```powershell
dotnet restore
dotnet run
```
App URL: `http://localhost:5000`

## OAuth Link (Use Proper Credentials)
Replace `YOUR_CLIENT_ID` with real Clover app client ID:
`https://sandbox.dev.clover.com/oauth/authorize?client_id=YOUR_CLIENT_ID&response_type=code&redirect_uri=http://localhost:5000/auth/callback`

## Token Flow
1. If `token.json` exists and is valid, app uses it first.
2. If `token.json` is missing, app uses `Clover:AccessToken` (or `CLOVER_ACCESS_TOKEN`) fallback.
3. If both are missing/invalid, payment calls fail and you must re-run OAuth with proper credentials.
4. Successful OAuth callback writes a fresh `token.json`.

## Local API Endpoints
- `GET /auth/callback`
- `POST /api/payment/checkout`
- `GET /api/payment/status/{paymentId}`

## Checkout Request (Amount in Dollars)
```json
{
  "description": "Test item",
  "amount": 10.50
}
```

## Clover APIs Used
- `POST /v3/merchants/{merchantId}/orders`
- `POST /v3/merchants/{merchantId}/orders/{orderId}/line_items`
- `GET /v3/merchants/{merchantId}/tenders`
- `POST /v3/merchants/{merchantId}/payments`
- `GET /v3/merchants/{merchantId}/payments/{paymentId}`

## Notes
- Invalid or expired token returns `401` with re-auth guidance.
- Currently I have saved token in appsetting.json if that is expired, re-run OAuth again with Client ID link is given above 
-
