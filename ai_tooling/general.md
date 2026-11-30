# EbaySellerTool — Project Overview

> **For AI agents:** read this first. Keep it current: when you add a feature, change the architecture, or make a notable decision, update the relevant section and add an entry to the [Changelog](#changelog).

## Purpose

eBay's bulk-listing UI is slow and awkward. This tool lets the owner list trading cards in bulk from an Excel sheet using the eBay Sell APIs. It runs as a console app and reports every listing that succeeded or failed.

## Business context

| Topic | Decision |
|---|---|
| Marketplace | **eBay Australia** (`EBAY_AU`), currency **AUD** |
| Products | TCG single cards, mostly **Yu-Gi-Oh!** and **Riftbound**, plus other games |
| Condition | All cards are **raw / ungraded** (Ungraded condition plus the *Card Condition* descriptor) |
| Images | **Local files** on the owner's PC, uploaded via the Media API before listing |
| Seller account | Business policies are on; an eBay Store with store categories exists |
| Listing format | Fixed price |

## Architecture

```
EbaySellerTool.slnx
src/
  EbaySellerTool.Core/        Domain models, Excel import/export, validation, eBay API clients, listing workflow
  EbaySellerTool.Storage/     Per-user files in %LOCALAPPDATA%\EbaySellerTool (DPAPI token, caches, setup settings); shared by CLI and API
  EbaySellerTool.Cli/         Console host (assembly name: ebaytool). Argument parsing and output only.
  EbaySellerTool.Api/         ASP.NET Core minimal API for the Angular UI; EF Core on SQL Server LocalDB
  EbaySellerTool.Migrations/  Console app that owns the database schema (numbered SQL scripts + journal table)
tests/
  EbaySellerTool.Tests/       xUnit tests (targets net10.0-windows so it can reference the API)
ai_tooling/                   Guidance for AI agents (this folder)
```

The Angular UI is a separate repo: `C:\Users\User\OneDrive\Desktop\Code\EbaySellerToolUI` (Angular 22 + Angular Material).

**Rule:** all business logic lives in **Core** and knows nothing about the console or HTTP. The CLI and the API are thin hosts over Core.

## API (EbaySellerTool.Api)

- Minimal API, `http://localhost:5080` (launch profile `http`); all routes under `/api`. Enums are serialised as strings. Malformed request bodies return 400 (a `StatusCodeSelector` on the exception handler), not 500.
- Endpoints build their common responses with `ApiResults`: `FieldProblem` (a 400 validation problem for one field), `ConflictProblem` (a 409 the seller can fix, such as a missing sign-in) and `OkOrNotFound`.
- Configuration, later sources winning:
  1. Its own `appsettings.json` (connection string `EbaySellerTool`, `Ebay`, `ListingDefaults`).
  2. User-secrets. It shares the CLI's `UserSecretsId`, so eBay and Anthropic secrets are shared.
  3. The CLI setup file, via `AddUserSettings()`.
  4. Settings saved in the app (`dbo.AppSettings`, via `AddDatabaseSettings()`).

  Core reads values that can change at runtime (`ListingDefaultsOptions`, `CardRecognitionOptions`) through `IOptionsMonitor`, so saved settings apply without a restart. `EbayOptions` (environment, marketplace) stays static.
- **Data** (`Data/`): `Batch` → `BatchCard` (columns mirror the Excel sheet; `ImagePaths` holds absolute paths joined with `|`), `ListingRun` → `ListingRunItem` (a stored copy of Core's `ListingOutcome`). `SellerToolDbContext` maps them; EF Core is used for data access only, never to create or migrate the schema.
- **Batches** (`Batches/`): `BatchCardRows.ToListingRow` presents a stored card as a sheet row (card ID = row number), so `BatchEvaluator` runs Core's parser and every validation rule, including batch rules like duplicate SKUs. Each card gets a `CardStatus` (`NeedsAttention` when it has errors, else `Listed` when it has a listing ID, else `Ready`) and a preview (generated SKU and title, condition, description HTML). Every write endpoint returns the whole re-evaluated batch.
- Endpoints: `GET /status`, `GET /store-categories`, `GET /runs?take=`, `GET|POST /batches`, `GET|PUT|DELETE /batches/{id}`, `POST /batches/{id}/cards`, `PUT|DELETE /batches/{id}/cards/{cardId}`, `POST /batches/{id}/cards/bulk-update` (null fields unchanged), `GET /cards/{cardId}/images/{index}` (serves only paths stored on the card).
- **Scans** (`Scans/`, phase 2): `POST /scans` (multipart `files`, up to 1 GB) saves each scan to the workspace and splits it with Core's `IScanSplitter`; it returns each card's image *file name*. `GET /scans/images/{fileName}` serves a card image. `POST /scans/images/{fileName}/recognize` reads one card with `ICardRecognizer` (409 when no Anthropic key is set). The UI calls it per card, at most 4 at a time, so details fill in progressively. `POST /batches/{id}/cards/from-scan` adds chosen cards (file name plus read details) to a batch. `POST /batches/{id}/cards/{cardId}/images` uploads a photo for a card. Uploads skip antiforgery (a local single-user app).
- **Runs** (`Runs/`, phase 3): `POST /batches/{id}/runs` `{isDryRun, cardIds?}` queues a run and returns 201 with its details. Without `cardIds` it takes every `Ready` card; with them, the requested cards that have no errors, including `Listed` ones (that is how listing edits are sent, as revisions). It returns 409 with a reason when the batch already has a Queued/Running run, when no cards qualify, or, for live runs, when setup is incomplete or eBay isn't signed in (`LiveListingReadiness`). `RunQueue` (an unbounded `Channel`) feeds `RunWorker` (a `BackgroundService`), which runs one at a time in a new scope through `RunExecutor`:
  1. Refreshes store categories for a live run; a failure, including a sign-in without `sell.stores`, only logs a warning.
  2. Re-validates the chosen cards. Cards that broke since queueing become `Invalid` items.
  3. Lists the cards through `IListingService`, or for a dry run saves the `DryRunPlanner` JSON in `ListingRuns.DryRunPlan`.
  4. `RunOutcomeRecorder` saves one `ListingRunItem` per card and copies `ListingId`, `OfferId` and `ListedAt` onto Listed/Revised cards. `ListedAt` is when the run read the cards, so edits made during a run still count as unsent.

  Progress lives only in memory (`RunProgressStore`, fed by `IProgress<ListingProgress>`). On startup, runs still Queued/Running from an earlier process are marked Failed ("interrupted"). `GET /runs?take=` lists runs with their status and counts. `GET /runs/{id}` returns details, live progress and items; it is projected so the plan isn't loaded on every poll. `GET /runs/{id}/dry-run-plan` returns the plan JSON.
- **Price suggestions** (`Pricing/`):
  - **Storage.** `dbo.CardPriceSuggestions` (migration `0004`) holds one row per card: `Query`, `Status` (`Suggested`, `NoListings`, `Failed`, `Accepted`, `Rejected`), price, listing count and range. The eBay search link isn't stored (migration `0005` dropped it): `PriceSuggestionDto.For` builds it from the card's full query (game, name and number), so it always matches the card.
  - **Pending state.** `CardDto.PriceSuggestion` is null until the card has a game, name and number. It is `Pending` when no row exists for the card's current query (`BatchCard.CurrentPriceSuggestion`). Editing the game, name or number therefore makes the card `Pending` again.
  - **Requesting.** The UI requests suggestions for pending cards itself, two at a time: `POST /batches/{id}/cards/{cardId}/price-suggestion` runs Core's `IPriceSuggester` and saves the result. An eBay failure is saved as `Failed` with its reason rather than thrown.
  - **Deciding.** `POST …/price-suggestion/accept` sets the price to the suggestion. `POST …/price-suggestion/reject` clears the price, as the owner decided. Both use `BatchCard.AcceptPriceSuggestion`/`RejectPriceSuggestion`, which do nothing unless a current suggestion is waiting, and return the batch.
- **Listings** (`Listings/`): `GET /listings` returns every card with a `ListingId`, across batches, newest first, with `HasUnsentChanges` (`UpdatedAt > ListedAt`) and current validation errors. The UI edits price and quantity through `bulk-update`, then starts one run per batch with those `cardIds`.
- **Settings** (`Settings/`, phase 4): settings chosen in the app are rows in `dbo.AppSettings (Scope, Name, Value, IsProtected, UpdatedAt)`.
  - `Name` is the configuration key (`SettingKeys`, e.g. `ListingDefaults:PaymentPolicyId`).
  - `Scope` is `Shared`, or the eBay environment for per-environment keys (policies and location).
  - Secrets (`CardRecognition:ApiKey`) are DPAPI-encrypted with Storage's `ProtectedSecrets`, and the API never returns them; `ApiKeySource` says where the key comes from.

  How the settings are read and written:
  - `DatabaseSettingsProvider` (plain `SqlClient`, because configuration is built before DI) loads the rows for `Shared` and the current environment. If the table is missing it fails with a "run the migrations" message.
  - `AppSettingsStore` writes through EF and then calls `ISettingsReloader.Reload()`. A blank value deletes the row, so the lower configuration layers apply again.
  - `SettingsQuery` reports the settings in effect.

  Endpoints, under `/settings`:
  - `GET /` returns all settings.
  - `PUT /listing` saves the category, policies and location.
  - `PUT|DELETE /description-template` saves the template, or resets to the built-in one. `POST /description-template/preview` renders a template on `DescriptionTemplates.SampleListing`.
  - `PUT|DELETE /card-reading` saves or removes the Anthropic key.
  - `POST /ebay/sign-in` returns the consent URL; `PendingSignIn` keeps one attempt for 15 minutes. `POST /ebay/sign-in/complete {redirectUrl}` finishes it.
  - `GET /ebay/account` returns the policies and locations to choose from, with `businessPoliciesEnabled: false` when business policies are off. `POST /ebay/business-policies/opt-in` turns them on.
  - `POST /ebay/locations` creates an inventory location on eBay. `POST /ebay/store-categories/refresh` refreshes the store categories.
  - eBay failures map to 409 (not signed in) or 502 (eBay's error).

  The eBay token stays in the DPAPI file (`ITokenStore`) because it's a credential rather than a setting. Store categories stay in their JSON cache, which is shared with the CLI.
- **Workspace** (`Workspace/`): `WorkspaceOptions.Root` (config `Workspace:Root`, default `%LOCALAPPDATA%\EbaySellerTool\workspace`) holds `scans/` and `images/`. `WorkspaceFiles` saves uploads with a timestamp prefix and a sanitised name, and finds images by **plain file name only**, so requests can't reach other paths.

**Data decision (owner, 2026-11-28): no Excel in the app.** All app data lives in the database; image files live in the workspace and are referenced from the database. The CLI still reads and writes sheets, and Core's Excel code stays for the CLI. Don't add Excel import or export to the API or UI. Settings chosen in the app (policies, location, category, template, Claude key) are stored in the database too (phase 4).

## Database and migrations (EbaySellerTool.Migrations)

- SQL Server LocalDB `(localdb)\MSSQLLocalDB`, database `EbaySellerTool`.
- **The schema is owned by numbered SQL scripts**, embedded in `EbaySellerTool.Migrations` under `Scripts/` (`0001_CreateBatchTables.sql`, …). Running the project creates the database if it is missing, ensures the journal table `dbo.SchemaMigrations (ScriptName PK, AppliedAt)`, skips scripts already recorded and runs each new one in a transaction together with its journal insert (a failed script rolls back completely). `GO` lines split a script into batches.
- **To change the schema:** add the next numbered script (never edit an applied one), update the matching entity and `SellerToolDbContext` mapping, then run `dotnet run --project src/EbaySellerTool.Migrations`.
- The API doesn't migrate on startup; run the migrations project first.

### Tech stack

- .NET 10, C#, nullable reference types enabled
- Microsoft.Extensions.Hosting / DependencyInjection / Configuration / Options
- `IHttpClientFactory` + `Microsoft.Extensions.Http.Resilience` for eBay calls (retries on 429/5xx)
- ClosedXML for Excel
- Spectre.Console for console output
- xUnit for tests
- Secrets stored in `dotnet user-secrets` (never committed)

## eBay integration

**Listing pipeline** (Inventory API, max 25 items per bulk call):

1. **Read and validate** the Excel sheet: required fields, price, item specifics, image files exist.
2. **Upload images**: Media API `createImageFromFile` returns eBay-hosted URLs. Cached by file hash so re-runs don't upload again.
3. **Inventory items**: `bulkCreateOrReplaceInventoryItem`, keyed by SKU (so re-runs are safe).
4. **Offers**: `bulkCreateOffer` sets price, category, store category, business policy IDs and `merchantLocationKey`.
5. **Publish**: `bulkPublishOffer` returns a `listingId` or errors for each offer.
6. **Report**: console summary plus `results_<timestamp>.xlsx` next to the input file.

**Supporting APIs**

- **OAuth**: authorization-code grant, refresh token stored locally. Scopes: `sell.inventory`, `sell.account`, plus the Media API scope.
- **Account API**: reads business policy IDs, creates the inventory location.
- **Taxonomy API**: fetches the required item specifics for a category (cached).
- **Stores**: store categories are set via `storeCategoryNames` on the offer.

**Known caveats**

- Listings created through the Inventory API should be revised through the API, not Seller Hub.
- Riftbound is a newer game, so check whether eBay AU has a `Game` aspect value for it.

**Confirmed in the EBAY_AU Sandbox (2026-09-27)** by publishing a real listing (shown as "Ungraded - Near mint or better"):

- Raw cards use condition `USED_VERY_GOOD` (Ungraded, ID 4000) plus condition descriptor `40001` (Card Condition), with values `400010` NM, `400011` LP, `400012` MP, `400013` HP. See `Ebay/Inventory/EbayCardConditions.cs`.
- Category `183454` (CCG Individual Cards) is valid on EBAY_AU, and the aspects `Game`, `Card Name`, `Set`, `Card Number`, `Rarity`, `Language` are accepted. The Taxonomy API could still list more recommended aspects.
- `Content-Language: en-AU` and `X-EBAY-C-MARKETPLACE-ID: EBAY_AU` headers are sent on every call.

**eBay API quirks handled in code**

- Bulk Inventory methods return **HTTP 400 with per-item `responses`** when every item fails. `EbayResponse` reads the body regardless of status, and `EbayInventoryClient` prefers item results over throwing.
- `bulkCreateOffer` for an existing SKU fails with **25002** "Offer entity already exists" (the offerId is in `parameters`). `OfferStep` then uses `getOffers?sku=` and `updateOffer`.
- `updateOffer` must not include `sku`, `marketplaceId` or `format`.
- Sandbox `GET /location` returns **500 / 25001** while the account has no locations; `EbayLocationClient` treats that as empty.
- Business policies need an opt-in (`/program/opt_in` `SELLING_POLICY_MANAGEMENT`); until then policy calls fail with **20403**. New Sandbox users have no policies, and `SandboxTestPolicies` creates minimal ones (AU_Regular shipping, 30-day returns, immediate pay).

## Configuration

`src/EbaySellerTool.Cli/appsettings.json` (copied to the build output), overridden by user-secrets:

- `Ebay`: `Environment` (Sandbox/Production), `MarketplaceId` (EBAY_AU), `Currency` (AUD), `Locale` (en_AU). Bound to `EbayOptions`.
- `Ebay:Sandbox` / `Ebay:Production`: `ClientId`, `ClientSecret`, `RuName`. These are **user-secrets only** (`UserSecretsId` ebay-seller-tool-cli, loaded explicitly in `Program.cs`). `EbayOptions.ActiveCredentials` picks the set for the current environment.

## Sign-in (Core/Ebay/Auth)

- **Authorization-code grant**, shared by `ebaytool auth` and the app's Settings page through `IEbaySignInService`:
  1. `Start()` builds the consent URL (`EbayOAuthClient.BuildConsentUrl`, random `state`, `prompt=login`).
  2. The user pastes the address of the page they land on after clicking Agree.
  3. `CompleteAsync` parses it with `AuthorizationRedirect`, which extracts and URL-decodes `code` and checks `state`. It exchanges the code at `/identity/v1/oauth2/token` (Basic auth with ClientId:ClientSecret, `redirect_uri` = RuName) and saves the token.

  `SignInResult.CanPasteAgain` separates a wrong paste, which can be retried, from eBay rejecting the code, which needs a new attempt. eBay's RuName accept page must be https, so a localhost redirect isn't possible and the paste step stays.
- Scopes (`EbayScopes.All`): `api_scope`, `sell.inventory` (also covers the Media API), `sell.account`, `sell.stores` (store categories). Refreshes send **no** scope parameter, so eBay reuses the consented scopes; adding a scope therefore only needs a new `auth` for the calls that use it.
- `EbayToken` holds the access token (about 2 h) and refresh token (about 18 months). `ITokenStore` persists it. The CLI implements it as `ProtectedFileTokenStore`: DPAPI-encrypted, in `%LOCALAPPDATA%\EbaySellerTool\token.<env>.bin`.
- `IAccessTokenProvider` loads the token, refreshes it 5 minutes before expiry and saves it. It throws `EbayNotSignedInException` when there is no token or the refresh token has expired.
- `EbayEndpoints` holds the sandbox and production base URLs (auth, api, apim for Media).
- **Sandbox limitation:** the Media API `createImageFromFile` is **not supported in Sandbox** (eBay docs), so Sandbox runs need a placeholder image URL instead of uploads.
- The CLI targets `net10.0-windows` (DPAPI and the OpenCV Windows runtime).

## eBay API clients (Core/Ebay)

- `EbayRestClient` (`Http/`) adds the bearer token, `Accept`, marketplace and `Content-Language` headers, serialises with `EbayJson.Options`, and returns `EbayResponse<T>` (status, value, errors, Location). `EnsureSuccess(operation)` throws `EbayApiException` with eBay's messages. The named HttpClient `EbayApi` uses the standard resilience handler (retries on 429/5xx, 60 s per attempt, 3 min total). Polly logs are filtered to Error in the CLI.
- `EbayInventoryClient` (bulk inventory items, offers, publish, find and update offer), `EbayLocationClient` (list and create a WAREHOUSE location), `EbayAccountClient` (list, create and opt in to business policies), and `EbayStoreClient` (`GET sell/stores/v1/store/categories`, flattened into `/Parent/Child` paths ordered by `order`; a 403 means the sign-in lacks `sell.stores`).
- **Images:** in Production, `CachingImageUploader` wraps `EbayMediaImageUploader`, which posts multipart to `apim.../commerce/media/v1_beta/image/create_image_from_file` and reads `imageUrl` from the body or from `GET` on the Location URI. The cache is `IImageUrlCache` keyed by the file's SHA-256; the CLI stores it as `JsonFileImageUrlCache` in `%LOCALAPPDATA%\EbaySellerTool\image-cache.<env>.json`. In the Sandbox, `SandboxPlaceholderImageUploader` returns `Ebay:SandboxPlaceholderImageUrl` (by default a sample card image from this public repo on GitHub).
- **Store categories:** `IStoreCategoryCatalog.RefreshAsync` fetches them and saves them through `IStoreCategoryCache` (the CLI's `JsonFileStoreCategoryCache`, `%LOCALAPPDATA%\EbaySellerTool\store-categories.<env>.json`). They are refreshed by `store-categories`, at the end of `setup`, and before a live `list`; a failed refresh just warns and keeps the saved copy. `StoreCategoryRule` validates offline against the saved copy (exact, case-sensitive match, with a hint when only the case differs) and is skipped if nothing has been saved yet. `ListingTemplateWriter` adds a Stop-style dropdown from the saved copy in the hidden `Lists` sheet, column B (column A holds conditions). `IStoreCategoryCache.LoadPaths()` (an extension) returns just the saved paths, or an empty list.
- The host registers `ITokenStore`, `IImageUrlCache` and `IStoreCategoryCache`. Everything else comes from `AddEbaySellerToolCore`, including the listing pipeline.

## Setup (`ebaytool setup`)

- Reads the fulfillment, payment and return policies for the marketplace. If business policies are off, it asks before opting in (or opts in with `--yes`). In the Sandbox it offers to create `SandboxTestPolicies` when none exist. With several policies it asks which to use (or takes the first with `--yes` or when it can't prompt).
- `--fulfillment-policy`, `--payment-policy` and `--return-policy` choose a policy by ID or name without prompting.
- Policies are shown by `BusinessPolicy.DisplayName` ("Name (ID)", unless eBay's name already ends with the ID); the app's Settings page uses the same label.
- Chooses an existing inventory location, or creates `home` from `--postcode`, `--suburb` and `--state` (or prompts for them); the country comes from the marketplace ID.
- Saves the IDs to `%LOCALAPPDATA%\EbaySellerTool\settings.<env>.json` under `ListingDefaults`. `Program.cs` loads that file after appsettings and user-secrets, so it overrides them.

## Listing defaults

`ListingDefaults`: `CategoryId`, `MerchantLocationKey`, `FulfillmentPolicyId`, `PaymentPolicyId`, `ReturnPolicyId`, `DescriptionTemplatePath`, `DescriptionTemplate` (template text from the app; takes precedence over the path). Bound to `ListingDefaultsOptions`. All except the templates are required for live listing; `GetMissingRequiredSettings()` reports the gaps, and `setup` or the app's Settings page fills them in.

## Listing pipeline (Core/Listing)

- `ListingService` splits the cards into batches of 25 and runs the `IListingStep`s in order on the still-active `ListingJob`s: `ImageUploadStep` → `InventoryItemStep` → `OfferStep` → `PublishStep`. An optional `IProgress<ListingProgress>` gets a report before each step, using the step's `Name` and the number of cards whose batch is done, and a final `Finished`.
- Each `ListingJob` tracks one card: image URLs, offer ID, listing ID, errors, warnings and final status (`Listed`, `Revised`, `Failed`). Rows that failed validation become `Invalid`, and dry runs are `DryRun`.
- **Re-runs:** if creating an offer fails, `OfferStep` looks up an existing offer for the SKU and updates it. If that offer is already live, the update revises the listing (`Revised`); otherwise it goes on to publish.
- An `EbayApiException` (the whole request failed) fails only the jobs in that batch; later batches still run.
- eBay access goes through `IEbayInventoryClient` and `IImageUploader`. The steps are registered in DI in pipeline order (`AddListingPipeline`); registration order is run order.
- `ListingRequestMapper` turns a `CardListing` into eBay `InventoryItemRequest` / `OfferRequest` DTOs (`Ebay/Inventory/Models`, serialised with `EbayJson.Options`).
- `ListingDescriptionBuilder` fills an HTML template with `{{Title}}`, `{{Game}}`, `{{CardName}}`, `{{SetName}}`, `{{CardNumber}}`, `{{Rarity}}`, `{{Language}}`, `{{Condition}}`, `{{Details}}` (list of filled-in fields) and `{{Description}}` (the row's own text); the list is `DescriptionTemplates.Placeholders`. Values are HTML-encoded. `DescriptionTemplates.Resolve` picks the template in this order: `DescriptionTemplate` text, then the `DescriptionTemplatePath` file, then the embedded `Descriptions/DefaultDescriptionTemplate.html`. The builder caches the result per setting value. `Build(listing, template)` renders a template that hasn't been saved, for previews.
- `DryRunPlanner` builds the exact bulk requests without calling eBay. Local `file:///` URIs stand in for image URLs.
- `ListingReportWriter` writes `results_<sheet>_<timestamp>.xlsx`: Row, SKU, Title, Status (colour-coded), Listing ID, Listing URL (hyperlink), Offer ID, Errors, Warnings.

## Scan splitting (Core/Scanning)

The owner scans card **fronts** on an A4 flatbed (HP printer via HP Smart), up to 9 cards in a 3×3 grid on a **white** background. Back scanning is intentionally out of scope for now and may be added later (front and back paired by grid position).

- `CardDetector` (OpenCvSharp) builds a foreground mask: pixels that are darker than the background **or** saturated (to catch pale coloured borders). It then applies a morphological close to fill small gaps and an **open** to remove the thin shadow lines scanners leave along the glass edges; both kernel sizes scale with the image. External contours are kept when they're big enough, close to the 63×88 mm card ratio (±0.2) and rectangular enough (≥0.85).
- `CardCropper` warps each `RotatedRect` to an upright portrait image, which straightens slightly rotated cards.
- `CardReadingOrder` numbers cards row by row, left to right, tolerating uneven rows.
- `ScanSplitter` saves `<scan>_card01.jpg`, `<scan>_card02.jpg`, … (JPEG quality 95).
- `ListingSheetAppender` adds one row per image to the Excel sheet with only `Images` filled in (as a path relative to the sheet), skipping images already listed.
- **Packages:** `OpenCvSharp4` (managed) is in Core, and the native `OpenCvSharp4.runtime.win` is in Cli and Tests. A Linux host (the future web API) would need the Linux runtime package instead.
- The regression test uses a real scan at `tests/EbaySellerTool.Tests/TestData/riftbound_scan.jpg` (9 Riftbound cards, two touching the scanner's edge shadows).
- **Scanning tips for users:** 600 DPI (the CLI warns under 1600 px on the longest side), a gap between cards, and about 1 cm from the glass edges.

## Workspace layout

Commands run from a workspace folder (`samples/` in this repo; the VS launch profiles set it as the working directory). Default folders are defined in `Cli/Commands/WorkspaceFolders.cs`:

| Folder | Contents |
|---|---|
| `sheets/` | Excel sheets you fill in (`production_test.xlsx` …). Image paths in them are relative to the sheet, e.g. `..\images\x.jpg`. |
| `scans/` | Raw flatbed scans (input to `split`). |
| `images/` | One cropped image per card (`split` output). |
| `results/` | `results_<sheet>_<timestamp>.xlsx` from `list` (live and dry run). |
| `dry-runs/` | `dryrun_<sheet>_<timestamp>.json` eBay request previews. |

Output folders are relative to the current directory and are created on demand.

## Price suggestions (Core/Pricing, Core/Ebay/Browse)

- **Browse API search** (`EbayBrowseClient`, `GET buy/browse/v1/item_summary/search`):
  - Auth uses an *application* token (client-credentials grant, scope `api_scope`) from `ApplicationTokenProvider`. It is cached in memory until 5 minutes before expiry and needs no seller sign-in.
  - It goes through a second `EbayRestClient` registered under the DI key `EbayRestClient.ApplicationKey`.
  - Filters: `itemLocationCountry` and `deliveryCountry` set to the marketplace country, `buyingOptions:{FIXED_PRICE}`, `conditionIds:{4000}` (Ungraded, which excludes slabs) and `category_ids` = the default category. It uses `sort=price`, which sorts by price plus postage.
  - The `X-EBAY-C-ENDUSERCTX` header `contextualLocation=country=AU,zip=<postcode>` makes eBay quote postage. `ShipFromPostcodeProvider` reads that postcode from the seller's ship-from location and caches it.
  - **Confirmed 2026-11-30:** the normal Production keyset can call Browse search, even though the Buy API docs mention partner approval. The default limit is 5,000 calls a day.
- **`PriceSuggester`:**
  - Runs two searches: the owner's query "game name number" (`PriceSuggestionQuery`, max 100 characters) and a wider "game name". Sellers write numbers many ways ("RAD-090/167", "RAD 090", "090/167"), so the exact query misses many listings.
  - Keeps AUD listings with quoted postage that pass `ListingTitleMatcher`. The title must contain every card-name word and the card's own number as whole words ("090", so "090a" alt arts fail), and must not contain lot, playset, alt or "3x" words.
  - Takes each seller's cheapest listing and suggests the **lowest** total, so the owner can match the cheapest competitor (owner's decision 2026-11-30; the first version used the median, which was too hard to compete with). The count and range of the 10 cheapest sellers come with it for context.
  - Results are live **asking** prices, not sold prices.
- Tried on 9 real Radiance cards: each found 10 sellers.

## Card recognition (Core/Recognition)

- `split --sheet` reads each cropped card with **Claude vision** (`ClaudeCardRecognizer`, official `Anthropic` NuGet SDK, beta Messages endpoint) and fills `Game`, `CardName`, `SetName`, `CardNumber`, `Rarity` and `Language` in the new rows via `ListingSheetAppender.AppendCardRows` / `ScannedCardRow`. Condition, price and store category are left for the owner.
- Model `claude-opus-5` by default (`CardRecognition:Model`). Structured output uses a JSON schema of nullable strings, so the model returns null rather than guessing. Server-side refusal fallback is enabled (`Fallbacks = new Default()` + beta `server-side-fallback-2026-07-01`). Images are downscaled to 1568 px on the longest side before sending.
- API key: user-secrets `CardRecognition:ApiKey` or the `ANTHROPIC_API_KEY` env var. Without one, `split` only fills Images and prints a hint. `--no-recognize` skips reading on purpose. Up to 4 cards are read concurrently.
- Failures are per card and non-fatal: the row still gets its image.

## CLI commands

```
ebaytool template <file.xlsx> [--force]  Generate a blank input sheet                          (done)
ebaytool validate <file.xlsx>            Check a sheet; no changes on eBay                    (done)
ebaytool split <scan|folder> [--output images] [--sheet sheets/file.xlsx] [--no-recognize]
                                         Cut scans into cards; add rows with Claude-read details (done)
ebaytool list <file.xlsx> --dry-run      Write dryrun_*.json (eBay requests) + results_*.xlsx (done)
ebaytool list <file.xlsx>                Live listing; shows status while running             (done)
ebaytool auth                            Sign in to eBay (OAuth); lasts about 18 months       (done)
ebaytool store-categories                List store categories and their StoreCategory paths  (done)
ebaytool setup [--yes] [--postcode --suburb --state]
                                         Choose policies and location; saved per environment  (done)
```

Exit codes: `0` success, `1` validation errors or failed listings, `2` invalid input (missing file, wrong extension), `3` feature not available yet. `setup` and `store-categories` run through `EbayCommandErrors.HandleAsync`: not signed in gives `2`, any other eBay failure gives `1`.

## Excel input format

- Sheet **`Cards`** (the first sheet is used if there's no `Cards` sheet). Row 1 holds the headers; each row after it is one listing. Blank rows are skipped.
- Header matching ignores case, spaces and underscores (`Card Name` = `CardName`).
- Column definitions (the single source of truth) live in `Core/Excel/ListingColumns.cs`. The template's `Instructions` sheet is generated from them.
- **Required:** `Game`, `CardName`, `CardCondition`, `Price`, `Images`.
- **Optional:** `SKU`, `Title`, `SetName`, `CardNumber`, `Rarity`, `Language`, `Quantity` (default 1), `StoreCategory`, `CategoryId`, `Description`.
- **StoreCategory:** a store category path such as `/Riftbound` (the leading `/` is optional; `StoreCategoryPaths.Normalize` adds it). It is checked against the saved store categories, and the template offers them as a dropdown.
- **Extra item specifics:** any `Aspect:<Name>` column (for example `Aspect:Edition`).
- **CardCondition:** `Near Mint or Better`, `Lightly Played (Excellent)`, `Moderately Played (Very Good)`, `Heavily Played (Poor)`, or the codes `NM` / `LP` / `MP` / `HP`. The template shows these as a dropdown.
- **Images:** local paths separated by `|` (max 24). Relative paths are resolved from the Excel file's folder, and quotes from Explorer's "Copy as path" are stripped.
- **CardNumber normalisation** (`Cards/CardNumbers.Normalize`, applied by the parser): the printed Riftbound form "SET · number/set size" becomes "SET-number". The separator can be `·`, `•`, `.`, `-` or spaces; "/set size" is optional; printed zeros and a leading or trailing letter are kept. Examples: `OGN · 197/298` → `OGN-197`, `VEN . 153/166` → `VEN-153`, `SFD - R04b` → `SFD-R04b`. Anything else (e.g. `LOB-EN001`) is kept as typed. The sheet file itself isn't rewritten.
- **Generated values:** a blank `SKU` becomes `CARDNUMBER-RARITY-CONDITION` (deterministic, so re-runs are safe; needs `CardNumber`). A blank `Title` is built from CardName, CardNumber, Rarity, SetName, Game and the condition code, skipping any part that would push it past 80 characters.

## Import pipeline (Core)

`ListingImportService` → `IListingSheetReader` (Excel → `ListingRow`) → `ICardListingParser` (row → `CardListing`, reporting type and required-field errors) → `ICardListingValidator` (runs every `IListingRule` and `IListingBatchRule` registered in DI).

- Every problem on a row is reported together, and one bad row never stops the others.
- **To add a validation rule:** implement `IListingRule` (per listing) or `IListingBatchRule` (across listings, such as duplicate SKUs), then register it in `ServiceCollectionExtensions.AddListingValidation`.

## Features

| Feature | Status |
|---|---|
| Solution structure (Core / Cli / Tests) | Done |
| Excel template, parser and validation (`template`, `validate`) | Done |
| eBay request mapping, description template, settings | Done |
| Listing pipeline (batching, steps, per-item results, re-run handling) | Done (tested with fakes) |
| Results report (`results_*.xlsx`) and `list --dry-run` | Done |
| Scan splitting: one image per card, rows added to the sheet (`split`) | Done (fronts only) |
| Card details read from images with Claude (`split`) | Done |
| Back scans paired with fronts | Future |
| HTTP clients for Inventory, Account and Media APIs | Done (Media is Production-only) |
| OAuth and token storage (`auth`) | Done |
| Setup command (policies, location) | Done |
| Taxonomy API aspect checks | Future |
| Image upload via Media API, with a cache | Done (untested until Production) |
| Live listing (list) | Done; verified in Sandbox |
| Angular UI (separate repo `EbaySellerToolUI`): shell, dashboard, batches list and editor | Done (phase 1) |
| API (`EbaySellerTool.Api`): status, batches, cards, bulk edit, runs list | Done (phase 1) |
| Script-based migrations (`EbaySellerTool.Migrations`) | Done |
| UI phase 2: scan upload with progressive Claude reading, add to batch, card photo upload | Done |
| UI phase 3: listing runs (dry run, live, in the background with progress) and Listings screen (edit and revise) | Done; verified in Sandbox |
| UI phase 4: Settings page (eBay sign-in, policies, location, category, store categories, description template, Claude key), stored in the database | Done |
| Price suggestions from AU eBay listings (Browse API), accept or reject per card | Done |

## Status and next steps (handoff)

> Keep this section short and current; it is where a new session picks up the work.

**Where things stand (2026-11-30).** The CLI is complete. The Angular UI covers every planned screen, plus the batch editor's select-all and price suggestions:

| Phase | Screens |
|---|---|
| 1 | Dashboard and batches |
| 2 | Scans |
| 3 | Listing runs and Listings |
| 4 | Settings |

The owner lists real cards from the app on Production. Both repos are pushed to `origin/main`: backend `60d645b`, UI `232b81b`.

**Run locally:**
1. Run the migrations project once after pulling: `dotnet run --project src/EbaySellerTool.Migrations`. Scripts `0001`–`0005` are applied.
2. Start the API on port 5080 (launch profile `http`).
3. Start the UI: `npx ng serve --port 4200` in `EbaySellerToolUI`. In PowerShell, refresh `PATH` from Machine and User first, or `npx` isn't found.

**Working rules agreed with the owner:**
- Commit each finished milestone in each repo touched, and don't push unless asked.
- Never commit the owner's own pending changes: `src/EbaySellerTool.Cli/appsettings.json` here and `.vscode/launch.json` in the UI repo.
- Never create, revise or end real Production listings or change real settings yourself. Test live behaviour on a second API instance:
  - set `Ebay__Environment=Sandbox` for listing, or keep Production for read-only Browse searches;
  - set `ConnectionStrings__EbaySellerTool` to a throwaway database, migrate it first and drop it afterwards.
- Read-only Production calls, such as Browse searches or reading policies, are fine.
- The owner sets secrets (eBay app keys in user-secrets, Claude key in Settings). Never handle them.

**Open items and ideas (not started):**
- **Exact-only pricing (offered to the owner).** The suggested price comes from both searches (exact plus game + name), but the eBay link shows only the exact search. The owner may prefer that the price come from exact-search listings only.
- **The owner's own listings count in price searches.** `excludeSellers` needs the seller's eBay username, which the tool doesn't know yet, so the owner's own listing could become the "lowest" price.
- **Special card numbers such as `RAD-SP5/005`.** `CardNumbers.Normalize` handles at most one leading letter, so `ListingTitleMatcher` keys on the set size "005" instead of "SP5". The card name still has to match, so the risk is low.
- **Card recognition (Claude vision) is untested live.** No Anthropic key was set while it was built.
- **Future features** from the table above: back scans, and Taxonomy API aspect checks.

## Changelog

- **2026-09-25**: Initial solution (Core, Cli, Tests), README, public GitHub repo `rthinh2002/EbaySellerTool`. Added `ai_tooling/` agent guidance.
- **2026-09-25**: Excel template generation, sheet reader, row parser, validation rules (title, SKU, price, quantity, images, category ID, duplicate SKUs), and the `template` / `validate` CLI commands (System.CommandLine + Spectre.Console). Auto-generated SKU and title. 43 unit tests.
- **2026-09-25**: eBay Inventory API request/response models and `ListingRequestMapper` (Ungraded condition + Card Condition descriptor, item specifics, AUD pricing, store category, policies). HTML description templates. `appsettings.json` settings. Listing pipeline (`ListingService` + image/inventory/offer/publish steps) with re-run handling, tested against a fake eBay client. Colour-coded `results_*.xlsx` report. `list --dry-run` command. 73 unit tests.
- **2026-09-25**: Visual Studio launch profiles (`samples/` working folder) and a sample sheet. `split` command: OpenCV card detection on white-background flatbed scans, straightening and cropping, reading-order numbering, and adding rows to the sheet. 83 unit tests.
- **2026-09-27**: eBay developer account approved (Sandbox keys first). OAuth sign-in: `auth` command, consent URL, code exchange, automatic refresh, DPAPI token store. Per-environment credentials in user-secrets. CLI now targets `net10.0-windows`. Found that the Media API image upload doesn't work in Sandbox. 95 unit tests.
- **2026-09-27**: eBay REST layer with retries; Inventory, Location, Account and Media clients; image URL cache; setup command; live list. First Sandbox listing published (item 110590796614) and re-run revised it. Found and handled the bulk-400, location-500 and business-policy opt-in quirks. 111 unit tests.
- **2026-09-27**: Production keyset exempted from Marketplace Account Deletion (the tool stores no other users' data); owner signed in to Production. The default description template now carries the owner's store text (condition sentence uses `{{Condition}}`). The Production account has 17 postage policies, 1 payment policy (eBay Managed Payments), 1 return policy (No Return Accepted) and no Inventory API location yet.
- **2026-09-27**: Production setup done: Cards Postage (240621730025), eBay Managed Payments (240620167025), No Return Accepted (240620161025), and location `home` at Kurralta Park SA 5037. Added the `sell.stores` scope and the `store-categories` command; the owner needs to run `auth` again. Setup can choose policies by option. Refreshes no longer send scopes.
- **2026-09-27**: Store categories are saved locally, StoreCategory is validated against them, and templates get a store category dropdown. The owner's store has YU-GI-OH! Singles, Pokemon Singles, Slabs, Playmats, POKEMON Accessories, Riftbound and Other. 121 unit tests.
- **2026-09-27**: First real Production listing (Flame Chompers, item 398436829376), including Media API image upload. Workspace reorganised into `sheets/`, `scans/`, `images/`, `results/` and `dry-runs/`. `split` reads card details with Claude vision and fills the new rows. 122 unit tests.
- **2026-11-30**: Price suggestions:
  - Core: the Browse API client with an application token, plus `PriceSuggester`, `ListingTitleMatcher` and `PriceSuggestionQuery`.
  - Migration `0004_CreateCardPriceSuggestions`.
  - API: endpoints to request, accept and reject a suggestion. The UI requests one automatically once a card has its game, name and number.
  - The batch editor shows "Suggested $x" with ✓ (use it) and ✗ (clear it), plus a link to the same search on eBay.
  - The owner's decisions: rejecting clears the price, suggestions run automatically, and the suggestion is the lowest total (switched from the median the same day).
  - 232 backend tests, 41 UI tests.
- **2026-11-28**: Behaviour-preserving refactor across the solution, removing duplicated code:
  - Core: `ListingWorkbookLayout.FindCardsSheet`, `BusinessPolicy.DisplayName`, `IStoreCategoryCache.LoadPaths()`, `BulkResponseMatcher.FailWithResponseErrors`.
  - Storage: `AppDataPaths.GetEnvironmentFilePath` names the per-environment files (names unchanged).
  - API: `ApiResults` for shared responses, `BatchMapper.ToErrors`, `BatchCard.AddImagePath`, and `ListingRunItem` joining and splitting its own message columns.
  - CLI: `EbayCommandErrors` for the eBay error handling in `setup` and `store-categories`.
  - Checked by running 55 API requests and the local CLI commands against the old and new builds (throwaway database). Responses and output were identical. 187 backend tests.
- **2026-11-28**: UI phase 4. Settings page and app settings in the database:
  - Migration `0003_CreateAppSettings`. A database configuration provider is layered last and reloads after each save.
  - Core consumers of listing defaults and the Claude key moved to `IOptionsMonitor`.
  - `IEbaySignInService`, now used by `ebaytool auth` too.
  - Template text setting with preview. The Claude key is stored DPAPI-encrypted.
  - Endpoints for policies, locations, business-policy opt-in and store-category refresh.
  - `EbayOptions.CountryCode`.
  - Sign-in error messages now point to Settings.
  - Tested on a throwaway Sandbox instance; the real settings were only read. 183 backend tests, 26 UI tests.
- **2026-11-28**: UI phase 3. Listing runs from the app:
  - Runs execute in a background queue with live progress (`IListingStep.Name`, `IListingService.ListAsync` with `IProgress<ListingProgress>`), plus a dry-run plan.
  - New pages: run list, run details (polls every 1.5 s while active) and Listings, where edits are sent to eBay as revisions.
  - Migration `0002_AddListingRunStatus` adds `Status`, `Error` and `DryRunPlan` to `ListingRuns`.
  - Verified against the Sandbox: item 110591983760 was listed, then revised twice. A Sandbox API instance was run with its own throwaway database.
  - 163 backend tests, 20 UI tests.
- **2026-11-28**: UI phase 2. Scan upload, per-card Claude reading, adding scanned cards to a batch, and photo upload for a card. API workspace for image files. Core gained `ImagePathList` (shared Images-cell parsing). Excel import/export was built and then removed at the owner's request: app data lives only in the database. 150 backend tests, 13 UI tests.
- **2026-11-28**: UI phase 1. New projects: `EbaySellerTool.Storage` (local files moved out of the CLI), `EbaySellerTool.Api` (minimal API, EF Core 10 on LocalDB) and `EbaySellerTool.Migrations` (owner's design: numbered SQL scripts recorded in `dbo.SchemaMigrations`, only new ones run). Core gained `IListingImportService.ImportRows`. EF Core pinned to 10.0.15 and `dotnet-ef` to 10 (EF 11 needs .NET 11). The Angular app has the shell, dashboard, batches list and batch editor connected to the API. 144 backend tests, 8 UI tests.
- **2026-11-28**: UI work started. Angular 22.3 + Angular Material scaffolded in the separate repo `C:\Users\User\OneDrive\Desktop\Code\EbaySellerToolUI`. Clickable mockup of Dashboard, Scan cards, Batch editor, Listing run, Listings and Settings. Decisions: the API will be a new `EbaySellerTool.Api` project in this solution, reusing Core; the database is SQL Server LocalDB (`(localdb)\MSSQLLocalDB`, database `EbaySellerTool`, created empty) via EF Core (`dotnet-ef` 11 installed). Node upgraded to 24.22 (the Angular CLI needs ≥ 24.15).
- **2026-09-28**: Printed card numbers such as `OGN · 197/298` and `SFD - R04b` are normalised to `OGN-197` / `SFD-R04b` when a sheet is read. `samples/` is git-ignored because it holds the owner's personal workspace; the tests use their own copy under `tests/.../TestData`. 135 unit tests.
