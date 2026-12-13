-- EasyFin - Personal Finance Tracker System Database
-- ==================================================
-- 5 Tables
-- USER
-- CATEGORY
-- PAYMENT METHOD
-- TRANSACTION
-- BUDGET
--
-- Database-level validation complements the ASP.NET Core backend.
-- Transaction_Date_Time uses Malaysia local time.
-- Lockout_Until is stored as UTC time without a time zone.

-- ============================================
-- 1. USER
-- ============================================
CREATE TABLE IF NOT EXISTS "User" (
    "User_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("User_ID" ~ '^CUS[0-9]{7}$'),
    "Email" VARCHAR(30) NOT NULL,
    "Password_Hash" VARCHAR(255) NOT NULL,
    -- Nullable because registration creates the account before profile completion.
    "First_Name" VARCHAR(30)
        CHECK ("First_Name" IS NULL OR char_length(BTRIM("First_Name")) BETWEEN 1 AND 30),
    "Last_Name" VARCHAR(30)
        CHECK ("Last_Name" IS NULL OR char_length(BTRIM("Last_Name")) BETWEEN 1 AND 30),
    "Gender" VARCHAR(10)
        CHECK ("Gender" IS NULL OR "Gender" IN ('Male', 'Female')),
    "Date_Of_Birth" DATE,
    "Failed_Login_Attempts" INTEGER NOT NULL DEFAULT 0
        CHECK ("Failed_Login_Attempts" >= 0),
    "Lockout_Until" TIMESTAMP,
    CONSTRAINT "CHK_User_Email_Format"
        CHECK ("Email" ~ '^[A-Za-z0-9]{1,20}@gmail[.]com$'),
    CONSTRAINT "UQ_User_Email" UNIQUE ("Email")
);

-- ============================================
-- 2. CATEGORY
-- ============================================
CREATE TABLE IF NOT EXISTS "Category" (
    "Category_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("Category_ID" ~ '^CAT[0-9]{7}$'),
    "Category_Name" VARCHAR(30) NOT NULL
        CHECK (
            char_length(BTRIM("Category_Name")) BETWEEN 1 AND 30
            AND "Category_Name" !~ '[[:cntrl:]]'
        ),
    "Category_Type" VARCHAR(10) NOT NULL
        CHECK ("Category_Type" IN ('Income', 'Expense')),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Category_User"
        FOREIGN KEY ("User_ID") REFERENCES "User" ("User_ID") ON DELETE RESTRICT,
    CONSTRAINT "UQ_Category_User_Name_Type"
        UNIQUE ("User_ID", "Category_Name", "Category_Type"),
    CONSTRAINT "UQ_Category_User_ID"
        UNIQUE ("User_ID", "Category_ID")
);

-- ============================================
-- 3. PAYMENT METHOD
-- ============================================
CREATE TABLE IF NOT EXISTS "Payment_Method" (
    "Payment_Method_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("Payment_Method_ID" ~ '^PMT[0-9]{7}$'),
    "Payment_Method_Name" VARCHAR(30) NOT NULL
        CHECK (
            char_length(BTRIM("Payment_Method_Name")) BETWEEN 1 AND 30
            AND "Payment_Method_Name" !~ '[[:cntrl:]]'
        ),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Payment_Method_User"
        FOREIGN KEY ("User_ID") REFERENCES "User" ("User_ID") ON DELETE RESTRICT,
    CONSTRAINT "UQ_Payment_Method_User_Name"
        UNIQUE ("User_ID", "Payment_Method_Name"),
    CONSTRAINT "UQ_Payment_Method_User_ID"
        UNIQUE ("User_ID", "Payment_Method_ID")
);

-- ============================================
-- 4. TRANSACTION
-- ============================================
CREATE TABLE IF NOT EXISTS "Transaction" (
    "Transaction_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("Transaction_ID" ~ '^TRN[0-9]{6}$'),
    "Amount" NUMERIC(10,2) NOT NULL
        CHECK ("Amount" > 0),
    "Transaction_Date_Time" TIMESTAMP NOT NULL
        DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'Asia/Kuala_Lumpur'),
    "Description" VARCHAR(30)
        CHECK (
            "Description" IS NULL
            OR (
                char_length(BTRIM("Description")) BETWEEN 1 AND 30
                AND "Description" !~ '[[:cntrl:]]'
            )
        ),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    "Payment_Method_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Transaction_User"
        FOREIGN KEY ("User_ID") REFERENCES "User" ("User_ID") ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID") ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Payment_Method_User"
        FOREIGN KEY ("User_ID", "Payment_Method_ID")
        REFERENCES "Payment_Method" ("User_ID", "Payment_Method_ID") ON DELETE RESTRICT
);

-- ============================================
-- 5. BUDGET
-- ============================================
CREATE TABLE IF NOT EXISTS "Budget" (
    "Budget_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("Budget_ID" ~ '^BUD[0-9]{7}$'),
    "Allocated_Amount" NUMERIC(10,2) NOT NULL
        CHECK ("Allocated_Amount" > 0),
    "Period_Type" VARCHAR(10) NOT NULL
        CHECK ("Period_Type" IN ('Weekly', 'Monthly', 'Yearly', 'Custom')),
    "Start_Date" DATE NOT NULL,
    "End_Date" DATE NOT NULL,
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive', 'Complete')),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Budget_User"
        FOREIGN KEY ("User_ID") REFERENCES "User" ("User_ID") ON DELETE RESTRICT,
    CONSTRAINT "FK_Budget_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID") ON DELETE RESTRICT,
    CONSTRAINT "CHK_Budget_Date_Range"
        CHECK ("End_Date" >= "Start_Date"),
    CONSTRAINT "CHK_Budget_Period_Dates"
        CHECK (
            ("Period_Type" = 'Weekly' AND "End_Date" = "Start_Date" + 6)
            OR
            ("Period_Type" = 'Monthly'
                AND "End_Date" = ("Start_Date" + INTERVAL '1 month' - INTERVAL '1 day')::DATE)
            OR
            ("Period_Type" = 'Yearly'
                AND "End_Date" = ("Start_Date" + INTERVAL '1 year' - INTERVAL '1 day')::DATE)
            OR
            ("Period_Type" = 'Custom' AND "End_Date" >= "Start_Date")
        )
);

-- ============================================
-- UPDATE BUDGET CONSTRAINTS FOR EXISTING DATABASES
-- ============================================
-- CREATE TABLE IF NOT EXISTS does not change constraints on an existing table.
ALTER TABLE "Budget" DROP CONSTRAINT IF EXISTS "Budget_Period_Type_check";
ALTER TABLE "Budget" DROP CONSTRAINT IF EXISTS "CHK_Budget_Period_Type";
ALTER TABLE "Budget"
    ADD CONSTRAINT "CHK_Budget_Period_Type"
    CHECK ("Period_Type" IN ('Weekly', 'Monthly', 'Yearly', 'Custom'));

ALTER TABLE "Budget" DROP CONSTRAINT IF EXISTS "CHK_Budget_Date_Range";
ALTER TABLE "Budget"
    ADD CONSTRAINT "CHK_Budget_Date_Range"
    CHECK ("End_Date" >= "Start_Date");

ALTER TABLE "Budget" DROP CONSTRAINT IF EXISTS "CHK_Budget_Period_Dates";
ALTER TABLE "Budget"
    ADD CONSTRAINT "CHK_Budget_Period_Dates"
    CHECK (
        ("Period_Type" = 'Weekly' AND "End_Date" = "Start_Date" + 6)
        OR
        ("Period_Type" = 'Monthly'
            AND "End_Date" = ("Start_Date" + INTERVAL '1 month' - INTERVAL '1 day')::DATE)
        OR
        ("Period_Type" = 'Yearly'
            AND "End_Date" = ("Start_Date" + INTERVAL '1 year' - INTERVAL '1 day')::DATE)
        OR
        ("Period_Type" = 'Custom' AND "End_Date" >= "Start_Date")
    );

-- ============================================
-- ============================================
-- APPLY NAME/DESCRIPTION CHECKS TO EXISTING TABLES
-- ============================================
-- CREATE TABLE IF NOT EXISTS does not update constraints on existing tables.
ALTER TABLE "Category"
    DROP CONSTRAINT IF EXISTS "Category_Category_Name_check";
ALTER TABLE "Category"
    DROP CONSTRAINT IF EXISTS "CHK_Category_Name";
ALTER TABLE "Category"
    ADD CONSTRAINT "CHK_Category_Name"
    CHECK (
        char_length(BTRIM("Category_Name")) BETWEEN 1 AND 30
        AND "Category_Name" !~ '[[:cntrl:]]'
    );

ALTER TABLE "Payment_Method"
    DROP CONSTRAINT IF EXISTS "Payment_Method_Payment_Method_Name_check";
ALTER TABLE "Payment_Method"
    DROP CONSTRAINT IF EXISTS "CHK_Payment_Method_Name";
ALTER TABLE "Payment_Method"
    ADD CONSTRAINT "CHK_Payment_Method_Name"
    CHECK (
        char_length(BTRIM("Payment_Method_Name")) BETWEEN 1 AND 30
        AND "Payment_Method_Name" !~ '[[:cntrl:]]'
    );

ALTER TABLE "Transaction"
    DROP CONSTRAINT IF EXISTS "Transaction_Description_check";
ALTER TABLE "Transaction"
    DROP CONSTRAINT IF EXISTS "CHK_Transaction_Description";
ALTER TABLE "Transaction"
    ADD CONSTRAINT "CHK_Transaction_Description"
    CHECK (
        "Description" IS NULL
        OR (
            char_length(BTRIM("Description")) BETWEEN 1 AND 30
            AND "Description" !~ '[[:cntrl:]]'
        )
    );

ALTER TABLE "Transaction"
    ALTER COLUMN "Transaction_Date_Time"
    SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'Asia/Kuala_Lumpur');


-- USER DATE VALIDATION
-- ============================================
-- Date of birth cannot be later than the UTC date, matching AuthController.
-- Lockout_Until is UTC; an unchanged expired lockout timestamp is allowed
-- when another user field is updated.
CREATE OR REPLACE FUNCTION validate_user_dates()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW."Date_Of_Birth" IS NOT NULL
       AND NEW."Date_Of_Birth" > (CURRENT_TIMESTAMP AT TIME ZONE 'UTC')::DATE THEN
        RAISE EXCEPTION 'Date of birth cannot be in the future.';
    END IF;

    IF NEW."Lockout_Until" IS NOT NULL THEN
        IF TG_OP = 'INSERT' THEN
            IF NEW."Lockout_Until" <= (CURRENT_TIMESTAMP AT TIME ZONE 'UTC') THEN
                RAISE EXCEPTION 'Lockout time must be in the future.';
            END IF;
        ELSIF NEW."Lockout_Until" IS DISTINCT FROM OLD."Lockout_Until" THEN
            IF NEW."Lockout_Until" <= (CURRENT_TIMESTAMP AT TIME ZONE 'UTC') THEN
                RAISE EXCEPTION 'Lockout time must be in the future.';
            END IF;
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS "TRG_User_Validate_Dates" ON "User";
CREATE TRIGGER "TRG_User_Validate_Dates"
BEFORE INSERT OR UPDATE ON "User"
FOR EACH ROW EXECUTE FUNCTION validate_user_dates();

-- ============================================
-- TRANSACTION DATE VALIDATION
-- ============================================
-- Matches FinanceController.MalaysiaNow() and permits historical transactions.
CREATE OR REPLACE FUNCTION validate_transaction_date()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW."Transaction_Date_Time" >
       (CURRENT_TIMESTAMP AT TIME ZONE 'Asia/Kuala_Lumpur') THEN
        RAISE EXCEPTION 'Transaction date and time cannot be in the future.';
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS "TRG_Transaction_Validate_Date" ON "Transaction";
CREATE TRIGGER "TRG_Transaction_Validate_Date"
BEFORE INSERT OR UPDATE ON "Transaction"
FOR EACH ROW EXECUTE FUNCTION validate_transaction_date();

-- ============================================
-- TRANSACTION REFERENCE VALIDATION
-- ============================================
-- A transaction must reference an active category and payment method
-- belonging to the same customer. Composite foreign keys enforce ownership.
CREATE OR REPLACE FUNCTION validate_transaction_references()
RETURNS TRIGGER AS $$
DECLARE
    category_status VARCHAR(10);
    payment_method_status VARCHAR(10);
BEGIN
    SELECT "Status" INTO category_status
    FROM "Category"
    WHERE "User_ID" = NEW."User_ID"
      AND "Category_ID" = NEW."Category_ID";

    IF NOT FOUND OR category_status <> 'Active' THEN
        RAISE EXCEPTION 'Transaction must use an active category belonging to the customer.';
    END IF;

    SELECT "Status" INTO payment_method_status
    FROM "Payment_Method"
    WHERE "User_ID" = NEW."User_ID"
      AND "Payment_Method_ID" = NEW."Payment_Method_ID";

    IF NOT FOUND OR payment_method_status <> 'Active' THEN
        RAISE EXCEPTION 'Transaction must use an active payment method belonging to the customer.';
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS "TRG_Transaction_Validate_References" ON "Transaction";
CREATE TRIGGER "TRG_Transaction_Validate_References"
BEFORE INSERT OR UPDATE ON "Transaction"
FOR EACH ROW EXECUTE FUNCTION validate_transaction_references();

-- ============================================
-- BUDGET CATEGORY VALIDATION
-- ============================================
-- A new budget or changed category must use an active Expense category
-- belonging to the same customer.
CREATE OR REPLACE FUNCTION validate_budget_category()
RETURNS TRIGGER AS $$
DECLARE
    category_type VARCHAR(10);
    category_status VARCHAR(10);
BEGIN
    IF TG_OP = 'INSERT'
       OR NEW."User_ID" IS DISTINCT FROM OLD."User_ID"
       OR NEW."Category_ID" IS DISTINCT FROM OLD."Category_ID" THEN

        SELECT "Category_Type", "Status"
        INTO category_type, category_status
        FROM "Category"
        WHERE "User_ID" = NEW."User_ID"
          AND "Category_ID" = NEW."Category_ID";

        IF NOT FOUND
           OR category_type <> 'Expense'
           OR category_status <> 'Active' THEN
            RAISE EXCEPTION 'Budget must use an active Expense category belonging to the customer.';
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS "TRG_Budget_Validate_Category" ON "Budget";
CREATE TRIGGER "TRG_Budget_Validate_Category"
BEFORE INSERT OR UPDATE ON "Budget"
FOR EACH ROW EXECUTE FUNCTION validate_budget_category();

-- ============================================
-- INDEXES
-- ============================================
CREATE INDEX IF NOT EXISTS "IX_Transaction_User_Date"
ON "Transaction" ("User_ID", "Transaction_Date_Time" DESC);

CREATE INDEX IF NOT EXISTS "IX_Budget_User_Dates"
ON "Budget" ("User_ID", "Start_Date", "End_Date");

CREATE INDEX IF NOT EXISTS "IX_Category_User_Status"
ON "Category" ("User_ID", "Status");

CREATE INDEX IF NOT EXISTS "IX_Payment_Method_User_Status"
ON "Payment_Method" ("User_ID", "Status");
