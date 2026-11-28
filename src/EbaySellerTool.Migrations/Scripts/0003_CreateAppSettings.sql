-- Settings chosen in the app. Each row is a configuration key (e.g. ListingDefaults:PaymentPolicyId) that the API layers
-- over appsettings.json, user-secrets and the CLI's setup file. Scope is 'Shared' or an eBay environment name, because
-- policies and locations differ between Sandbox and Production. Protected values are DPAPI-encrypted for the Windows user.
CREATE TABLE dbo.AppSettings (
    Scope nvarchar(20) NOT NULL,
    Name nvarchar(200) NOT NULL,
    Value nvarchar(max) NOT NULL,
    IsProtected bit NOT NULL CONSTRAINT DF_AppSettings_IsProtected DEFAULT 0,
    UpdatedAt datetimeoffset NOT NULL,
    CONSTRAINT PK_AppSettings PRIMARY KEY (Scope, Name)
);
