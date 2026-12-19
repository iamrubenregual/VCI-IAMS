-- Trial balance snapshot schema for MySQL 8.0.
CREATE TABLE IF NOT EXISTS `TrialBalanceSnapshotSequences` (
    `AsOfDate` DATE NOT NULL,
    `LastVersion` INT NOT NULL,
    PRIMARY KEY (`AsOfDate`)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `TrialBalanceSnapshots` (
    `Id` BIGINT NOT NULL AUTO_INCREMENT,
    `AsOfDate` DATE NOT NULL,
    `Version` INT NOT NULL,
    `CreatedByUserId` INT NOT NULL,
    `CreatedByUsername` VARCHAR(50) NOT NULL,
    `CreatedAtUtc` DATETIME(6) NOT NULL,
    PRIMARY KEY (`Id`),
    UNIQUE KEY `UK_TrialBalanceSnapshot_DateVersion` (`AsOfDate`, `Version`)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `TrialBalanceSnapshotAccounts` (
    `Id` BIGINT NOT NULL AUTO_INCREMENT,
    `SnapshotId` BIGINT NOT NULL,
    `AccountId` INT NOT NULL,
    `AccountCode` VARCHAR(50) NOT NULL,
    `AccountName` VARCHAR(200) NOT NULL,
    `NetBalance` DECIMAL(18,2) NOT NULL,
    PRIMARY KEY (`Id`),
    UNIQUE KEY `UK_TrialBalanceSnapshot_Account` (`SnapshotId`, `AccountId`),
    CONSTRAINT `FK_TrialBalanceSnapshotAccounts_Snapshot`
        FOREIGN KEY (`SnapshotId`) REFERENCES `TrialBalanceSnapshots` (`Id`)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `TrialBalanceSnapshotDetails` (
    `Id` BIGINT NOT NULL AUTO_INCREMENT,
    `SnapshotAccountId` BIGINT NOT NULL,
    `JournalEntryLineId` BIGINT NOT NULL,
    `JournalEntryId` INT NOT NULL,
    `JournalNumber` VARCHAR(30) NOT NULL,
    `EntryDate` DATE NOT NULL,
    `EntryStatus` VARCHAR(20) NOT NULL,
    `LineNumber` INT NOT NULL,
    `DepartmentName` VARCHAR(100) NULL,
    `Description` VARCHAR(500) NULL,
    `ReferenceNumber` VARCHAR(50) NULL,
    `DebitAmount` DECIMAL(18,2) NOT NULL,
    `CreditAmount` DECIMAL(18,2) NOT NULL,
    PRIMARY KEY (`Id`),
    UNIQUE KEY `UK_TrialBalanceSnapshot_Line` (`SnapshotAccountId`, `JournalEntryLineId`),
    CONSTRAINT `FK_TrialBalanceSnapshotDetails_Account`
        FOREIGN KEY (`SnapshotAccountId`) REFERENCES `TrialBalanceSnapshotAccounts` (`Id`)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `TrialBalanceSnapshotSeals` (
    `SnapshotId` BIGINT NOT NULL,
    PRIMARY KEY (`SnapshotId`),
    CONSTRAINT `FK_TrialBalanceSnapshotSeals_Snapshot`
        FOREIGN KEY (`SnapshotId`) REFERENCES `TrialBalanceSnapshots` (`Id`)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS `TrialBalanceSnapshotApprovals` (
    `SnapshotId` BIGINT NOT NULL,
    `ApprovedByUserId` INT NOT NULL,
    `ApprovedByUsername` VARCHAR(50) NOT NULL,
    `ApprovedAtUtc` DATETIME(6) NOT NULL,
    PRIMARY KEY (`SnapshotId`),
    CONSTRAINT `FK_TrialBalanceSnapshotApprovals_Snapshot`
        FOREIGN KEY (`SnapshotId`) REFERENCES `TrialBalanceSnapshotSeals` (`SnapshotId`)
) ENGINE=InnoDB;

-- Snapshot contents and approvals are append-only, including for the app's DB user.
-- A database administrator can still alter the schema and should restrict that privilege.
CREATE TRIGGER IF NOT EXISTS `TB_Snapshots_NoUpdate` BEFORE UPDATE ON `TrialBalanceSnapshots`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance snapshots are immutable';
CREATE TRIGGER IF NOT EXISTS `TB_Snapshots_NoDelete` BEFORE DELETE ON `TrialBalanceSnapshots`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance snapshots are immutable';
CREATE TRIGGER IF NOT EXISTS `TB_Accounts_NoUpdate` BEFORE UPDATE ON `TrialBalanceSnapshotAccounts`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance snapshots are immutable';
CREATE TRIGGER IF NOT EXISTS `TB_Accounts_NoDelete` BEFORE DELETE ON `TrialBalanceSnapshotAccounts`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance snapshots are immutable';
CREATE TRIGGER IF NOT EXISTS `TB_Details_NoUpdate` BEFORE UPDATE ON `TrialBalanceSnapshotDetails`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance snapshots are immutable';
CREATE TRIGGER IF NOT EXISTS `TB_Details_NoDelete` BEFORE DELETE ON `TrialBalanceSnapshotDetails`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance snapshots are immutable';
CREATE TRIGGER IF NOT EXISTS `TB_Approvals_NoUpdate` BEFORE UPDATE ON `TrialBalanceSnapshotApprovals`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance approvals are immutable';
CREATE TRIGGER IF NOT EXISTS `TB_Approvals_NoDelete` BEFORE DELETE ON `TrialBalanceSnapshotApprovals`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance approvals are immutable';
CREATE TRIGGER IF NOT EXISTS `TB_Seals_NoUpdate` BEFORE UPDATE ON `TrialBalanceSnapshotSeals`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance seals are immutable';
CREATE TRIGGER IF NOT EXISTS `TB_Seals_NoDelete` BEFORE DELETE ON `TrialBalanceSnapshotSeals`
    FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance seals are immutable';

DELIMITER $$
CREATE TRIGGER IF NOT EXISTS `TB_Accounts_NoInsertAfterSeal` BEFORE INSERT ON `TrialBalanceSnapshotAccounts`
FOR EACH ROW
BEGIN
    IF EXISTS (SELECT 1 FROM `TrialBalanceSnapshotSeals` WHERE `SnapshotId` = NEW.`SnapshotId`) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance snapshot is sealed';
    END IF;
END$$
CREATE TRIGGER IF NOT EXISTS `TB_Details_NoInsertAfterSeal` BEFORE INSERT ON `TrialBalanceSnapshotDetails`
FOR EACH ROW
BEGIN
    IF EXISTS (SELECT 1 FROM `TrialBalanceSnapshotAccounts` a
               JOIN `TrialBalanceSnapshotSeals` s ON s.`SnapshotId` = a.`SnapshotId`
               WHERE a.`Id` = NEW.`SnapshotAccountId`) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Trial balance snapshot is sealed';
    END IF;
END$$
DELIMITER ;
