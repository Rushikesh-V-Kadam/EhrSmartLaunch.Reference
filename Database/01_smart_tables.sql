-- =====================================================================================================
-- DTR SMART App Launch tables (Oracle 12.1.0.2 or later: CHECK ... IS JSON). Run once in the EHR schema.
-- Built and used ONLY by the EHR application (launch API A1 and the SMART authorization endpoints S1-S4).
-- The Payer Gateway and the FHIR API do not read these tables.
-- Secrets and codes are never stored as they are: the key is base64url(SHA-256(value)).
-- =====================================================================================================

-- Payer DTR apps allowed to sign in (one row per app; insert a row when a payer is onboarded).
CREATE TABLE PA_SMART_CLIENT (
    CLIENT_ID           VARCHAR2(100)   NOT NULL,           -- client_id given to the payer
    INSURANCE_PLAN_ID   NUMBER(10),                         -- payer of the app (= PA_PAYER.INSURANCE_PLAN_ID); NULL = any launch
    CLIENT_NAME         VARCHAR2(200),
    CLIENT_TYPE         VARCHAR2(20)    NOT NULL,           -- public | confidential
    CLIENT_SECRET_HASH  VARCHAR2(64),                       -- confidential only: base64url(SHA-256(secret))
    REDIRECT_URIS_JSON  CLOB            NOT NULL,           -- ["https://dtr.payer.example/callback"]  exact match
    ALLOWED_SCOPES      VARCHAR2(2000),                     -- space separated; NULL = every supported scope
    ENABLED             NUMBER(1)       DEFAULT 1 NOT NULL, -- 0 = blocked
    CONSTRAINT PK_PA_SMART_CLIENT PRIMARY KEY (CLIENT_ID),
    CONSTRAINT CK_PA_SMART_CLIENT_TYPE CHECK (CLIENT_TYPE IN ('public', 'confidential')),
    CONSTRAINT CK_PA_SMART_CLIENT_URIS CHECK (REDIRECT_URIS_JSON IS JSON)
);

-- One row per opened DTR app (A1). Usable until EXPIRES_AT (15 minutes). Every click = a new row.
CREATE TABLE PA_SMART_LAUNCH (
    LAUNCH_ID             VARCHAR2(64)    NOT NULL,   -- 32 hex chars, cryptographic random (never a sequence)
    INSURANCE_PLAN_ID     NUMBER(10)      NOT NULL,   -- payer (= PA_PAYER.INSURANCE_PLAN_ID)
    PATIENT_ID            VARCHAR2(64)    NOT NULL,   -- token response "patient"
    ENCOUNTER_ID          VARCHAR2(64),               -- token response "encounter" (optional)
    USER_PRACTITIONER_ID  VARCHAR2(64),               -- clinician who opened the app (fhirUser)
    COVERAGE_ID           VARCHAR2(64),               -- fhirContext Coverage/{id} (optional)
    ORDERS_JSON           CLOB            NOT NULL,   -- [{"OrderID":"ord-2-home-pd","OrderType":"ServiceRequest"}]
    APP_URL               VARCHAR2(2000)  NOT NULL,   -- order-sign link.url
    APP_CONTEXT           CLOB,                       -- order-sign link.appContext, UNCHANGED
    CREATED_AT            TIMESTAMP       NOT NULL,   -- UTC
    EXPIRES_AT            TIMESTAMP       NOT NULL,   -- UTC
    FIRST_USED_AT         TIMESTAMP,                  -- UTC; first S1 call with this launch (audit)
    CONSTRAINT PK_PA_SMART_LAUNCH PRIMARY KEY (LAUNCH_ID),
    CONSTRAINT CK_PA_SMART_LAUNCH_ORDERS CHECK (ORDERS_JSON IS JSON)
);
CREATE INDEX IX_PA_SMART_LAUNCH_PATIENT ON PA_SMART_LAUNCH (PATIENT_ID, CREATED_AT);

-- One-time authorization codes (S2 creates, S3 uses). Lives 2 minutes. S3 must read AND delete in one statement:
--   DELETE FROM PA_SMART_AUTH_CODE WHERE CODE_HASH = :codeHash
--   RETURNING CLIENT_ID, REDIRECT_URI, SCOPE, CODE_CHALLENGE, LAUNCH_ID, USER_ID, PRACTITIONER_ID, EXPIRES_AT INTO ...;
CREATE TABLE PA_SMART_AUTH_CODE (
    CODE_HASH        VARCHAR2(64)    NOT NULL,   -- base64url(SHA-256(code))
    CLIENT_ID        VARCHAR2(100)   NOT NULL,   -- = PA_SMART_CLIENT.CLIENT_ID
    REDIRECT_URI     VARCHAR2(2000)  NOT NULL,
    SCOPE            VARCHAR2(2000)  NOT NULL,   -- granted scopes
    CODE_CHALLENGE   VARCHAR2(128)   NOT NULL,   -- PKCE S256
    LAUNCH_ID        VARCHAR2(64)    NOT NULL,   -- = PA_SMART_LAUNCH.LAUNCH_ID
    USER_ID          VARCHAR2(200)   NOT NULL,   -- signed-in user (IdP subject) -> access token "sub"
    PRACTITIONER_ID  VARCHAR2(64),               -- EHR practitioner of that user -> fhirUser
    EXPIRES_AT       TIMESTAMP       NOT NULL,   -- UTC
    CONSTRAINT PK_PA_SMART_AUTH_CODE PRIMARY KEY (CODE_HASH)
);

-- Example payer app (local mock payer, public client):
-- INSERT INTO PA_SMART_CLIENT (CLIENT_ID, INSURANCE_PLAN_ID, CLIENT_NAME, CLIENT_TYPE, CLIENT_SECRET_HASH,
--                              REDIRECT_URIS_JSON, ALLOWED_SCOPES, ENABLED)
-- VALUES ('payer1001-dtr-app', 1001, 'Mock payer DTR app (test)', 'public', NULL,
--         '["http://localhost:5300/callback"]', NULL, 1);

-- Clean-up job (e.g. daily):
--   DELETE FROM PA_SMART_AUTH_CODE WHERE EXPIRES_AT < SYS_EXTRACT_UTC(SYSTIMESTAMP);
--   DELETE FROM PA_SMART_LAUNCH    WHERE EXPIRES_AT < SYS_EXTRACT_UTC(SYSTIMESTAMP) - INTERVAL '30' DAY;
