-- EasyFin database schema (PostgreSQL)
-- 11 core tables based on the approved Attribute Table.
-- Password is stored as entered to match the current academic project specification.

CREATE TABLE IF NOT EXISTS "User" (
    "User_ID" VARCHAR(10) PRIMARY KEY CHECK ("User_ID" ~ '^CUS[0-9]{4}$'),
    "Email" VARCHAR(254) NOT NULL,
    "Password" VARCHAR(20) NOT NULL,
    "First_Name" VARCHAR(30) NOT NULL CHECK (char_length("First_Name") BETWEEN 1 AND 30),
    "Last_Name" VARCHAR(30) NOT NULL CHECK (char_length("Last_Name") BETWEEN 1 AND 30),
    "Gender" VARCHAR(10),
    "Date_Of_Birth" DATE CHECK ("Date_Of_Birth" IS NULL OR "Date_Of_Birth" <= CURRENT_DATE),
    "Phone_Number" VARCHAR(20),
    "Phone_Updated_At" TIMESTAMPTZ,
    "Address" VARCHAR(255),
    "Security_Question_1" VARCHAR(40),
    "Security_Answer_Hash_1" VARCHAR(64),
    "Security_Question_2" VARCHAR(40),
    "Security_Answer_Hash_2" VARCHAR(64),
    "Security_Question_3" VARCHAR(40),
    "Security_Answer_Hash_3" VARCHAR(64),
    "Failed_Login_Attempts" INTEGER NOT NULL DEFAULT 0 CHECK ("Failed_Login_Attempts" >= 0),
    "Lockout_Until_Date" DATE,
    "Lockout_Until_Time" TIME
);
ALTER TABLE "User" ADD COLUMN IF NOT EXISTS "Phone_Updated_At" TIMESTAMPTZ;
ALTER TABLE "User" ADD COLUMN IF NOT EXISTS "Address" VARCHAR(255);
ALTER TABLE "User" ADD COLUMN IF NOT EXISTS "Security_Question_1" VARCHAR(40);
ALTER TABLE "User" ADD COLUMN IF NOT EXISTS "Security_Answer_Hash_1" VARCHAR(64);
ALTER TABLE "User" ADD COLUMN IF NOT EXISTS "Security_Question_2" VARCHAR(40);
ALTER TABLE "User" ADD COLUMN IF NOT EXISTS "Security_Answer_Hash_2" VARCHAR(64);
ALTER TABLE "User" ADD COLUMN IF NOT EXISTS "Security_Question_3" VARCHAR(40);
ALTER TABLE "User" ADD COLUMN IF NOT EXISTS "Security_Answer_Hash_3" VARCHAR(64);
CREATE UNIQUE INDEX IF NOT EXISTS "IX_User_Email_Lower" ON "User" (LOWER("Email"));


-- Local demonstration account matching the current EasyFin sidebar profile.
INSERT INTO "User" ("User_ID", "Email", "Password", "First_Name", "Last_Name", "Failed_Login_Attempts")
VALUES ('CUS0001', 'alex.carter@email.com', 'demo123', 'Alex', 'Carter', 0)
ON CONFLICT ("User_ID") DO NOTHING;

CREATE TABLE IF NOT EXISTS "Category" (
    "Category_ID" VARCHAR(10) PRIMARY KEY CHECK ("Category_ID" ~ '^CAT[0-9]{4}$'),
    "Category_Name" VARCHAR(30) NOT NULL CHECK (char_length("Category_Name") BETWEEN 1 AND 30),
    "Category_Type" VARCHAR(10) NOT NULL CHECK ("Category_Type" IN ('Income', 'Expense')),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active' CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE,
    CONSTRAINT "UQ_Category_User_Name_Type" UNIQUE ("User_ID", "Category_Name", "Category_Type")
);

CREATE TABLE IF NOT EXISTS "Payment_Method" (
    "Payment_Method_ID" VARCHAR(10) PRIMARY KEY CHECK ("Payment_Method_ID" ~ '^PMT[0-9]{4}$'),
    "Payment_Method_Name" VARCHAR(30) NOT NULL CHECK (char_length("Payment_Method_Name") BETWEEN 1 AND 30),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active' CHECK ("Status" IN ('Active', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE,
    CONSTRAINT "UQ_Payment_Method_User_Name" UNIQUE ("User_ID", "Payment_Method_Name")
);

CREATE TABLE IF NOT EXISTS "Recurring_Schedule" (
    "Schedule_ID" VARCHAR(10) PRIMARY KEY CHECK ("Schedule_ID" ~ '^SCH[0-9]{4}$'),
    "Schedule_Title" VARCHAR(50) NOT NULL,
    "Schedule_Type" VARCHAR(10) NOT NULL CHECK ("Schedule_Type" IN ('Income', 'Expense')),
    "Amount" NUMERIC(10,2) NOT NULL CHECK ("Amount" > 0),
    "Frequency" VARCHAR(15) NOT NULL CHECK ("Frequency" IN ('Daily', 'Weekly', 'Monthly', 'Yearly')),
    "Next_Due_Date" DATE NOT NULL,
    "Description_Schedule" VARCHAR(255),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active' CHECK ("Status" IN ('Active', 'Paused', 'Completed', 'Inactive')),
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE,
    "Category_ID" VARCHAR(10) NOT NULL REFERENCES "Category"("Category_ID") ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS "Recurring_Occurrence" (
    "Occurrence_ID" VARCHAR(10) PRIMARY KEY CHECK ("Occurrence_ID" ~ '^OCC[0-9]{4}$'),
    "Due_Date" DATE NOT NULL,
    "Scheduled_Amount" NUMERIC(10,2) NOT NULL CHECK ("Scheduled_Amount" > 0),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Pending' CHECK ("Status" IN ('Pending', 'Completed', 'Skipped', 'Overdue')),
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE,
    "Schedule_ID" VARCHAR(10) NOT NULL REFERENCES "Recurring_Schedule"("Schedule_ID") ON DELETE CASCADE,
    CONSTRAINT "UQ_Occurrence_Schedule_Due" UNIQUE ("Schedule_ID", "Due_Date")
);

CREATE TABLE IF NOT EXISTS "Transaction" (
    "Transaction_ID" VARCHAR(10) PRIMARY KEY CHECK ("Transaction_ID" ~ '^TRN[0-9]{6}$'),
    "Amount" NUMERIC(10,2) NOT NULL CHECK ("Amount" > 0),
    "Transaction_Date" DATE NOT NULL,
    "Transaction_Time" TIME NOT NULL,
    "Transaction_Type" VARCHAR(10) NOT NULL CHECK ("Transaction_Type" IN ('Income', 'Expense')),
    "Description" VARCHAR(255),
    "Occurrence_ID" VARCHAR(10) UNIQUE REFERENCES "Recurring_Occurrence"("Occurrence_ID") ON DELETE SET NULL,
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE,
    "Category_ID" VARCHAR(10) NOT NULL REFERENCES "Category"("Category_ID") ON DELETE RESTRICT,
    "Payment_Method_ID" VARCHAR(10) NOT NULL REFERENCES "Payment_Method"("Payment_Method_ID") ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS "Budget" (
    "Budget_ID" VARCHAR(10) PRIMARY KEY CHECK ("Budget_ID" ~ '^BDG[0-9]{4}$'),
    "Allocated_Amount" NUMERIC(10,2) NOT NULL CHECK ("Allocated_Amount" > 0),
    "Period_Type" VARCHAR(10) NOT NULL CHECK ("Period_Type" IN ('Weekly', 'Monthly', 'Yearly', 'Custom')),
    "Start_Date" DATE NOT NULL,
    "End_Date" DATE NOT NULL,
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active' CHECK ("Status" IN ('Active', 'Inactive', 'Completed')),
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE,
    "Category_ID" VARCHAR(10) NOT NULL REFERENCES "Category"("Category_ID") ON DELETE RESTRICT,
    CHECK ("End_Date" >= "Start_Date")
);

CREATE TABLE IF NOT EXISTS "Savings_Goal" (
    "Goal_ID" VARCHAR(10) PRIMARY KEY CHECK ("Goal_ID" ~ '^GOL[0-9]{4}$'),
    "Target_Amount" NUMERIC(10,2) NOT NULL CHECK ("Target_Amount" > 0),
    "Target_Date" DATE,
    "Description" VARCHAR(255),
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE,
    "Goal_Name" VARCHAR(50) NOT NULL CHECK (char_length("Goal_Name") BETWEEN 1 AND 50)
);

CREATE TABLE IF NOT EXISTS "Savings_Contribution" (
    "Contribution_ID" VARCHAR(10) PRIMARY KEY CHECK ("Contribution_ID" ~ '^CON[0-9]{4}$'),
    "Amount" NUMERIC(10,2) NOT NULL CHECK ("Amount" > 0),
    "Contribution_Date" DATE NOT NULL,
    "Description" VARCHAR(255),
    "Goal_ID" VARCHAR(10) NOT NULL REFERENCES "Savings_Goal"("Goal_ID") ON DELETE CASCADE,
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS "Debt_Record" (
    "Debt_ID" VARCHAR(10) PRIMARY KEY CHECK ("Debt_ID" ~ '^DBT[0-9]{4}$'),
    "Debt_Type" VARCHAR(10) NOT NULL CHECK ("Debt_Type" IN ('Borrowed', 'Lent')),
    "Person_Name" VARCHAR(50) NOT NULL,
    "Principal_Amount" NUMERIC(10,2) NOT NULL CHECK ("Principal_Amount" > 0),
    "Debt_Date" DATE NOT NULL,
    "Due_Date" DATE,
    "Repayment_Duration_Months" INTEGER CHECK ("Repayment_Duration_Months" IS NULL OR "Repayment_Duration_Months" BETWEEN 1 AND 999),
    "Description" VARCHAR(255),
    "Status" VARCHAR(10) NOT NULL DEFAULT 'Active' CHECK ("Status" IN ('Active', 'Settled', 'Overdue')),
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE,
    CHECK ("Due_Date" IS NULL OR "Due_Date" >= "Debt_Date")
);

CREATE TABLE IF NOT EXISTS "Debt_Repayment" (
    "Repayment_ID" VARCHAR(10) PRIMARY KEY CHECK ("Repayment_ID" ~ '^RPT[0-9]{4}$'),
    "Amount" NUMERIC(10,2) NOT NULL CHECK ("Amount" > 0),
    "Repayment_Date" DATE NOT NULL,
    "Description" VARCHAR(255),
    "Debt_ID" VARCHAR(10) NOT NULL REFERENCES "Debt_Record"("Debt_ID") ON DELETE CASCADE,
    "User_ID" VARCHAR(10) NOT NULL REFERENCES "User"("User_ID") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_Transaction_User_Date" ON "Transaction" ("User_ID", "Transaction_Date" DESC);
CREATE INDEX IF NOT EXISTS "IX_Budget_User_Dates" ON "Budget" ("User_ID", "Start_Date", "End_Date");
CREATE INDEX IF NOT EXISTS "IX_Contribution_Goal_Date" ON "Savings_Contribution" ("Goal_ID", "Contribution_Date");
CREATE INDEX IF NOT EXISTS "IX_Occurrence_User_Due" ON "Recurring_Occurrence" ("User_ID", "Due_Date");
CREATE INDEX IF NOT EXISTS "IX_Debt_User_Status" ON "Debt_Record" ("User_ID", "Status");
CREATE INDEX IF NOT EXISTS "IX_Repayment_Debt_Date" ON "Debt_Repayment" ("Debt_ID", "Repayment_Date");
