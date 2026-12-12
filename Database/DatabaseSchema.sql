-- EasyFin - Personal Finance Tracker System Database
-- PostgreSQL schema: five tables
-- Profile fields remain nullable until the user completes the first-login profile step.
-- Future Date_Of_Birth validation is enforced by the ASP.NET Core API.

-- ============================================
-- 1. USER
-- ============================================
CREATE TABLE IF NOT EXISTS "User" (
    "User_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("User_ID" ~ '^CUS[0-9]{7}$'),
    "Email" VARCHAR(30) NOT NULL,
    CONSTRAINT "CHK_User_Email_Format"
        CHECK ("Email" ~ '^[A-Za-z0-9]{1,20}@gmail[.]com$'),
    "Password_Hash" VARCHAR(255) NOT NULL,
    "First_Name" VARCHAR(30)
        CHECK (
            "First_Name" IS NULL
            OR char_length(BTRIM("First_Name")) BETWEEN 1 AND 30
        ),
    "Last_Name" VARCHAR(30)
        CHECK (
            "Last_Name" IS NULL
            OR char_length(BTRIM("Last_Name")) BETWEEN 1 AND 30
        ),
    "Gender" VARCHAR(10)
        CHECK ("Gender" IS NULL OR "Gender" IN ('Male', 'Female', 'Other')),
    "Date_Of_Birth" DATE,
    "Failed_Login_Attempts" INTEGER NOT NULL DEFAULT 0
        CHECK ("Failed_Login_Attempts" >= 0),
    "Lockout_Until" TIMESTAMP,
    CONSTRAINT "UQ_User_Email" UNIQUE ("Email")
);

-- ============================================
-- 2. CATEGORY
-- ============================================
CREATE TABLE IF NOT EXISTS "Category" (
    "Category_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("Category_ID" ~ '^CAT[0-9]{7}$'),
    "Category_Name" VARCHAR(30) NOT NULL
        CHECK (char_length(BTRIM("Category_Name")) BETWEEN 1 AND 30),
    "Category_Type" VARCHAR(10) NOT NULL
        CHECK ("Category_Type" IN ('Income', 'Expense')),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Category_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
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
        CHECK (char_length(BTRIM("Payment_Method_Name")) BETWEEN 1 AND 30),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Payment_Method_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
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
    "Transaction_Date_Time" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "Description" VARCHAR(30)
        CHECK (
            "Description" IS NULL
            OR char_length(BTRIM("Description")) BETWEEN 1 AND 30
        ),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    "Payment_Method_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Transaction_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Payment_Method_User"
        FOREIGN KEY ("User_ID", "Payment_Method_ID")
        REFERENCES "Payment_Method" ("User_ID", "Payment_Method_ID")
        ON DELETE RESTRICT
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
        CHECK ("Period_Type" IN ('Weekly', 'Monthly', 'Custom')),
    "Start_Date" DATE NOT NULL,
    "End_Date" DATE NOT NULL,
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive', 'Complete')),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Budget_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Budget_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "CHK_Budget_Date_Range"
        CHECK ("End_Date" >= "Start_Date")
);

-- INDEXES
CREATE INDEX IF NOT EXISTS "IX_Transaction_User_Date"
    ON "Transaction" ("User_ID", "Transaction_Date_Time" DESC);
CREATE INDEX IF NOT EXISTS "IX_Budget_User_Dates"
    ON "Budget" ("User_ID", "Start_Date", "End_Date");
CREATE INDEX IF NOT EXISTS "IX_Category_User_Status"
    ON "Category" ("User_ID", "Status");
CREATE INDEX IF NOT EXISTS "IX_Payment_Method_User_Status"
    ON "Payment_Method" ("User_ID", "Status");
),
    "Password_Hash" VARCHAR(255) NOT NULL,
    "First_Name" VARCHAR(30)
        CHECK (
            "First_Name" IS NULL
            OR char_length(BTRIM("First_Name")) BETWEEN 1 AND 30
        ),
    "Last_Name" VARCHAR(30)
        CHECK (
            "Last_Name" IS NULL
            OR char_length(BTRIM("Last_Name")) BETWEEN 1 AND 30
        ),
    "Gender" VARCHAR(10)
        CHECK ("Gender" IS NULL OR "Gender" IN ('Male', 'Female', 'Other')),
    "Date_Of_Birth" DATE,
    "Failed_Login_Attempts" INTEGER NOT NULL DEFAULT 0
        CHECK ("Failed_Login_Attempts" >= 0),
    "Lockout_Until" TIMESTAMP,
    CONSTRAINT "UQ_User_Email" UNIQUE ("Email")
);

-- ============================================
-- 2. CATEGORY
-- ============================================
CREATE TABLE IF NOT EXISTS "Category" (
    "Category_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("Category_ID" ~ '^CAT[0-9]{7}$'),
    "Category_Name" VARCHAR(30) NOT NULL
        CHECK (char_length(BTRIM("Category_Name")) BETWEEN 1 AND 30),
    "Category_Type" VARCHAR(10) NOT NULL
        CHECK ("Category_Type" IN ('Income', 'Expense')),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Category_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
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
        CHECK (char_length(BTRIM("Payment_Method_Name")) BETWEEN 1 AND 30),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Payment_Method_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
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
    "Transaction_Date_Time" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "Description" VARCHAR(30)
        CHECK (
            "Description" IS NULL
            OR char_length(BTRIM("Description")) BETWEEN 1 AND 30
        ),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    "Payment_Method_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Transaction_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Payment_Method_User"
        FOREIGN KEY ("User_ID", "Payment_Method_ID")
        REFERENCES "Payment_Method" ("User_ID", "Payment_Method_ID")
        ON DELETE RESTRICT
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
        CHECK ("Period_Type" IN ('Weekly', 'Monthly', 'Custom')),
    "Start_Date" DATE NOT NULL,
    "End_Date" DATE NOT NULL,
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive', 'Complete')),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Budget_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Budget_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "CHK_Budget_Date_Range"
        CHECK ("End_Date" >= "Start_Date")
);

-- INDEXES
CREATE INDEX IF NOT EXISTS "IX_Transaction_User_Date"
    ON "Transaction" ("User_ID", "Transaction_Date_Time" DESC);
CREATE INDEX IF NOT EXISTS "IX_Budget_User_Dates"
    ON "Budget" ("User_ID", "Start_Date", "End_Date");
CREATE INDEX IF NOT EXISTS "IX_Category_User_Status"
    ON "Category" ("User_ID", "Status");
CREATE INDEX IF NOT EXISTS "IX_Payment_Method_User_Status"
    ON "Payment_Method" ("User_ID", "Status");
),
    "Password_Hash" VARCHAR(255) NOT NULL,
    "First_Name" VARCHAR(30)
        CHECK (
            "First_Name" IS NULL
            OR char_length(BTRIM("First_Name")) BETWEEN 1 AND 30
        ),
    "Last_Name" VARCHAR(30)
        CHECK (
            "Last_Name" IS NULL
            OR char_length(BTRIM("Last_Name")) BETWEEN 1 AND 30
        ),
    "Gender" VARCHAR(10)
        CHECK ("Gender" IS NULL OR "Gender" IN ('Male', 'Female', 'Other')),
    "Date_Of_Birth" DATE,
    "Failed_Login_Attempts" INTEGER NOT NULL DEFAULT 0
        CHECK ("Failed_Login_Attempts" >= 0),
    "Lockout_Until" TIMESTAMP,
    CONSTRAINT "UQ_User_Email" UNIQUE ("Email")
);

-- ============================================
-- 2. CATEGORY
-- ============================================
CREATE TABLE IF NOT EXISTS "Category" (
    "Category_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("Category_ID" ~ '^CAT[0-9]{7}$'),
    "Category_Name" VARCHAR(30) NOT NULL
        CHECK (char_length(BTRIM("Category_Name")) BETWEEN 1 AND 30),
    "Category_Type" VARCHAR(10) NOT NULL
        CHECK ("Category_Type" IN ('Income', 'Expense')),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Category_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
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
        CHECK (char_length(BTRIM("Payment_Method_Name")) BETWEEN 1 AND 30),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Payment_Method_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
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
    "Transaction_Date_Time" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "Description" VARCHAR(30)
        CHECK (
            "Description" IS NULL
            OR char_length(BTRIM("Description")) BETWEEN 1 AND 30
        ),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    "Payment_Method_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Transaction_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Payment_Method_User"
        FOREIGN KEY ("User_ID", "Payment_Method_ID")
        REFERENCES "Payment_Method" ("User_ID", "Payment_Method_ID")
        ON DELETE RESTRICT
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
        CHECK ("Period_Type" IN ('Weekly', 'Monthly', 'Custom')),
    "Start_Date" DATE NOT NULL,
    "End_Date" DATE NOT NULL,
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive', 'Complete')),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Budget_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Budget_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "CHK_Budget_Date_Range"
        CHECK ("End_Date" >= "Start_Date")
);

-- INDEXES
CREATE INDEX IF NOT EXISTS "IX_Transaction_User_Date"
    ON "Transaction" ("User_ID", "Transaction_Date_Time" DESC);
CREATE INDEX IF NOT EXISTS "IX_Budget_User_Dates"
    ON "Budget" ("User_ID", "Start_Date", "End_Date");
CREATE INDEX IF NOT EXISTS "IX_Category_User_Status"
    ON "Category" ("User_ID", "Status");
CREATE INDEX IF NOT EXISTS "IX_Payment_Method_User_Status"
    ON "Payment_Method" ("User_ID", "Status");
),
    "Password_Hash" VARCHAR(255) NOT NULL,
    "First_Name" VARCHAR(30)
        CHECK (
            "First_Name" IS NULL
            OR char_length(BTRIM("First_Name")) BETWEEN 1 AND 30
        ),
    "Last_Name" VARCHAR(30)
        CHECK (
            "Last_Name" IS NULL
            OR char_length(BTRIM("Last_Name")) BETWEEN 1 AND 30
        ),
    "Gender" VARCHAR(10)
        CHECK ("Gender" IS NULL OR "Gender" IN ('Male', 'Female', 'Other')),
    "Date_Of_Birth" DATE,
    "Failed_Login_Attempts" INTEGER NOT NULL DEFAULT 0
        CHECK ("Failed_Login_Attempts" >= 0),
    "Lockout_Until" TIMESTAMP,
    CONSTRAINT "UQ_User_Email" UNIQUE ("Email")
);

-- ============================================
-- 2. CATEGORY
-- ============================================
CREATE TABLE IF NOT EXISTS "Category" (
    "Category_ID" VARCHAR(10) PRIMARY KEY
        CHECK ("Category_ID" ~ '^CAT[0-9]{7}$'),
    "Category_Name" VARCHAR(30) NOT NULL
        CHECK (char_length(BTRIM("Category_Name")) BETWEEN 1 AND 30),
    "Category_Type" VARCHAR(10) NOT NULL
        CHECK ("Category_Type" IN ('Income', 'Expense')),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Category_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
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
        CHECK (char_length(BTRIM("Payment_Method_Name")) BETWEEN 1 AND 30),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Payment_Method_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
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
    "Transaction_Date_Time" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "Description" VARCHAR(30)
        CHECK (
            "Description" IS NULL
            OR char_length(BTRIM("Description")) BETWEEN 1 AND 30
        ),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    "Payment_Method_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Transaction_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Transaction_Payment_Method_User"
        FOREIGN KEY ("User_ID", "Payment_Method_ID")
        REFERENCES "Payment_Method" ("User_ID", "Payment_Method_ID")
        ON DELETE RESTRICT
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
        CHECK ("Period_Type" IN ('Weekly', 'Monthly', 'Custom')),
    "Start_Date" DATE NOT NULL,
    "End_Date" DATE NOT NULL,
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active'
        CHECK ("Status" IN ('Active', 'Inactive', 'Complete')),
    "User_ID" VARCHAR(10) NOT NULL,
    "Category_ID" VARCHAR(10) NOT NULL,
    CONSTRAINT "FK_Budget_User"
        FOREIGN KEY ("User_ID")
        REFERENCES "User" ("User_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "FK_Budget_Category_User"
        FOREIGN KEY ("User_ID", "Category_ID")
        REFERENCES "Category" ("User_ID", "Category_ID")
        ON DELETE RESTRICT,
    CONSTRAINT "CHK_Budget_Date_Range"
        CHECK ("End_Date" >= "Start_Date")
);

-- INDEXES
CREATE INDEX IF NOT EXISTS "IX_Transaction_User_Date"
    ON "Transaction" ("User_ID", "Transaction_Date_Time" DESC);
CREATE INDEX IF NOT EXISTS "IX_Budget_User_Dates"
    ON "Budget" ("User_ID", "Start_Date", "End_Date");
CREATE INDEX IF NOT EXISTS "IX_Category_User_Status"
    ON "Category" ("User_ID", "Status");
CREATE INDEX IF NOT EXISTS "IX_Payment_Method_User_Status"
    ON "Payment_Method" ("User_ID", "Status");
