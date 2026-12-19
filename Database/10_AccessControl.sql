-- Additive access-control schema for an existing VCI-IAMS MySQL database.
-- Run after MySQL_Migration.sql. This script preserves existing users, roles,
-- and role assignments.

CREATE TABLE IF NOT EXISTS `Permissions` (
    `PermissionId` INT AUTO_INCREMENT NOT NULL,
    `PermissionCode` VARCHAR(50) NOT NULL,
    `PermissionName` VARCHAR(100) NOT NULL,
    `Module` VARCHAR(50) NOT NULL,
    `ActionType` VARCHAR(20) NOT NULL,
    `Description` VARCHAR(255) NULL,
    `IsActive` BOOLEAN NOT NULL DEFAULT 1,
    PRIMARY KEY (`PermissionId`),
    UNIQUE KEY `UK_Permissions_Code` (`PermissionCode`),
    INDEX `IX_Permissions_Module_Action` (`Module`, `ActionType`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `RolePermissions` (
    `RolePermissionId` INT AUTO_INCREMENT NOT NULL,
    `RoleId` INT NOT NULL,
    `PermissionId` INT NOT NULL,
    `AssignedBy` VARCHAR(100) NOT NULL,
    `AssignedDate` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`RolePermissionId`),
    UNIQUE KEY `UK_RolePermissions_Role_Permission` (`RoleId`, `PermissionId`),
    INDEX `IX_RolePermissions_PermissionId` (`PermissionId`),
    CONSTRAINT `FK_RolePermissions_Role` FOREIGN KEY (`RoleId`)
        REFERENCES `Roles` (`RoleId`) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT `FK_RolePermissions_Permission` FOREIGN KEY (`PermissionId`)
        REFERENCES `Permissions` (`PermissionId`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `RoleAccessRequests` (
    `RoleAccessRequestId` INT AUTO_INCREMENT NOT NULL,
    `UserId` INT NOT NULL,
    `RoleId` INT NOT NULL,
    `Reason` VARCHAR(500) NOT NULL,
    `Status` VARCHAR(20) NOT NULL DEFAULT 'Pending',
    `RequestedDate` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `ReviewedByUserId` INT NULL,
    `ReviewedDate` DATETIME NULL,
    `ReviewComment` VARCHAR(500) NULL,
    PRIMARY KEY (`RoleAccessRequestId`),
    INDEX `IX_RoleAccessRequests_User_Role_Status` (`UserId`, `RoleId`, `Status`),
    INDEX `IX_RoleAccessRequests_Status_RequestedDate` (`Status`, `RequestedDate`),
    INDEX `IX_RoleAccessRequests_RoleId_Status` (`RoleId`, `Status`),
    CONSTRAINT `CHK_RoleAccessRequests_Status`
        CHECK (`Status` IN ('Pending', 'Approved', 'Rejected')),
    CONSTRAINT `FK_RoleAccessRequests_User` FOREIGN KEY (`UserId`)
        REFERENCES `Users` (`UserId`) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT `FK_RoleAccessRequests_Role` FOREIGN KEY (`RoleId`)
        REFERENCES `Roles` (`RoleId`) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT `FK_RoleAccessRequests_Reviewer` FOREIGN KEY (`ReviewedByUserId`)
        REFERENCES `Users` (`UserId`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `RoleAssignmentAudit` (
    `RoleAssignmentAuditId` INT AUTO_INCREMENT NOT NULL,
    `UserId` INT NOT NULL,
    `RoleId` INT NOT NULL,
    `ChangedByUserId` INT NOT NULL,
    `ActionType` VARCHAR(20) NOT NULL,
    `Reason` VARCHAR(500) NOT NULL,
    `ChangedDate` DATETIME NOT NULL,
    PRIMARY KEY (`RoleAssignmentAuditId`),
    INDEX `IX_RoleAssignmentAudit_User_ChangedDate` (`UserId`, `ChangedDate`),
    CONSTRAINT `CHK_RoleAssignmentAudit_ActionType`
        CHECK (`ActionType` IN ('Granted', 'Revoked')),
    CONSTRAINT `FK_RoleAssignmentAudit_User` FOREIGN KEY (`UserId`)
        REFERENCES `Users` (`UserId`) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT `FK_RoleAssignmentAudit_Role` FOREIGN KEY (`RoleId`)
        REFERENCES `Roles` (`RoleId`) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT `FK_RoleAssignmentAudit_ChangedBy` FOREIGN KEY (`ChangedByUserId`)
        REFERENCES `Users` (`UserId`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

START TRANSACTION;

INSERT INTO `Permissions` (`PermissionCode`, `PermissionName`, `Module`, `ActionType`, `Description`)
VALUES
    ('DASHBOARD_VIEW', 'View dashboard', 'CORE', 'VIEW', 'View the accounting dashboard'),
    ('COA_VIEW', 'View chart of accounts', 'ACCOUNTING', 'VIEW', 'View chart of accounts'),
    ('COA_CREATE', 'Create accounts', 'ACCOUNTING', 'CREATE', 'Create chart of accounts'),
    ('COA_EDIT', 'Edit accounts', 'ACCOUNTING', 'EDIT', 'Edit chart of accounts'),
    ('COA_DELETE', 'Deactivate accounts', 'ACCOUNTING', 'DELETE', 'Deactivate chart of accounts'),
    ('FISCAL_PERIOD_VIEW', 'View fiscal periods', 'ACCOUNTING', 'VIEW', 'View fiscal years and periods'),
    ('FISCAL_YEAR_CREATE', 'Create fiscal years', 'ACCOUNTING', 'CREATE', 'Create fiscal years'),
    ('FISCAL_YEAR_EDIT', 'Edit fiscal years', 'ACCOUNTING', 'EDIT', 'Edit fiscal years'),
    ('FISCAL_YEAR_CLOSE', 'Close fiscal years', 'ACCOUNTING', 'PROCESS', 'Close fiscal years'),
    ('FISCAL_PERIOD_CLOSE', 'Close fiscal periods', 'ACCOUNTING', 'PROCESS', 'Close fiscal periods'),
    ('JE_VIEW', 'View journal entries', 'ACCOUNTING', 'VIEW', 'View journal entries'),
    ('JE_CREATE', 'Create journal entries', 'ACCOUNTING', 'CREATE', 'Create draft journal entries'),
    ('JE_EDIT', 'Edit journal entries', 'ACCOUNTING', 'EDIT', 'Edit journal entries'),
    ('JE_POST', 'Post journal entries', 'ACCOUNTING', 'POST', 'Post journal entries to the general ledger'),
    ('JE_REVERSE', 'Reverse journal entries', 'ACCOUNTING', 'POST', 'Reverse posted journal entries'),
    ('JE_VOID', 'Void journal entries', 'ACCOUNTING', 'EDIT', 'Void draft journal entries'),
    ('JE_DELETE', 'Delete draft journal entries', 'ACCOUNTING', 'DELETE', 'Delete draft journal entries'),
    ('GL_VIEW', 'View general ledger', 'ACCOUNTING', 'VIEW', 'View general ledger activity'),
    ('TB_VIEW', 'View trial balance', 'ACCOUNTING', 'VIEW', 'View the live trial balance'),
    ('TB_SNAPSHOT_CREATE', 'Create trial balance snapshots', 'ACCOUNTING', 'CREATE', 'Save trial balance snapshots'),
    ('TB_SNAPSHOT_APPROVE', 'Approve trial balance snapshots', 'ACCOUNTING', 'APPROVE', 'Approve trial balance snapshots'),
    ('ACCESS_REQUEST_REVIEW', 'Review role requests', 'SECURITY', 'APPROVE', 'Approve or reject role-access requests'),
    ('ROLE_ASSIGNMENT_MANAGE', 'View role assignments', 'SECURITY', 'MANAGE', 'View current role assignments')
ON DUPLICATE KEY UPDATE
    `PermissionName` = VALUES(`PermissionName`),
    `Module` = VALUES(`Module`),
    `ActionType` = VALUES(`ActionType`),
    `Description` = VALUES(`Description`),
    `IsActive` = 1;

-- Reset this application's permission mappings to the approved least-privilege baseline.
DELETE rp
FROM `RolePermissions` rp
JOIN `Permissions` p ON p.`PermissionId` = rp.`PermissionId`
WHERE p.`PermissionCode` IN (
    'DASHBOARD_VIEW', 'COA_VIEW', 'COA_CREATE', 'COA_EDIT', 'COA_DELETE',
    'FISCAL_PERIOD_VIEW', 'FISCAL_YEAR_CREATE', 'FISCAL_YEAR_EDIT', 'FISCAL_YEAR_CLOSE', 'FISCAL_PERIOD_CLOSE',
    'JE_VIEW', 'JE_CREATE', 'JE_EDIT', 'JE_POST', 'JE_REVERSE', 'JE_VOID', 'JE_DELETE',
    'GL_VIEW', 'TB_VIEW', 'TB_SNAPSHOT_CREATE', 'TB_SNAPSHOT_APPROVE',
    'ACCESS_REQUEST_REVIEW', 'ROLE_ASSIGNMENT_MANAGE'
)
AND rp.`RolePermissionId` > 0;

-- Super Admin is the only role that can review role requests or view assignments.
INSERT IGNORE INTO `RolePermissions` (`RoleId`, `PermissionId`, `AssignedBy`)
SELECT r.`RoleId`, p.`PermissionId`, 'SYSTEM'
FROM `Roles` r
CROSS JOIN `Permissions` p
WHERE r.`RoleName` = 'Super Admin';

-- Finance Director: broad accounting operations and snapshot approval.
INSERT IGNORE INTO `RolePermissions` (`RoleId`, `PermissionId`, `AssignedBy`)
SELECT r.`RoleId`, p.`PermissionId`, 'SYSTEM'
FROM `Roles` r
JOIN `Permissions` p ON p.`PermissionCode` IN (
    'DASHBOARD_VIEW', 'COA_VIEW', 'COA_CREATE', 'COA_EDIT', 'COA_DELETE',
    'FISCAL_PERIOD_VIEW', 'FISCAL_YEAR_CREATE', 'FISCAL_YEAR_EDIT', 'FISCAL_YEAR_CLOSE', 'FISCAL_PERIOD_CLOSE',
    'JE_VIEW', 'JE_CREATE', 'JE_EDIT', 'JE_POST', 'JE_REVERSE', 'JE_VOID', 'JE_DELETE',
    'GL_VIEW', 'TB_VIEW', 'TB_SNAPSHOT_CREATE', 'TB_SNAPSHOT_APPROVE'
)
WHERE r.`RoleName` = 'Finance Director';

-- Chief Accountant: accounting operations and snapshot approval.
INSERT IGNORE INTO `RolePermissions` (`RoleId`, `PermissionId`, `AssignedBy`)
SELECT r.`RoleId`, p.`PermissionId`, 'SYSTEM'
FROM `Roles` r
JOIN `Permissions` p ON p.`PermissionCode` IN (
    'DASHBOARD_VIEW', 'COA_VIEW', 'COA_CREATE', 'COA_EDIT',
    'FISCAL_PERIOD_VIEW', 'FISCAL_YEAR_CREATE', 'FISCAL_YEAR_EDIT', 'FISCAL_YEAR_CLOSE', 'FISCAL_PERIOD_CLOSE',
    'JE_VIEW', 'JE_CREATE', 'JE_EDIT', 'JE_POST', 'JE_REVERSE', 'JE_VOID', 'JE_DELETE',
    'GL_VIEW', 'TB_VIEW', 'TB_SNAPSHOT_CREATE', 'TB_SNAPSHOT_APPROVE'
)
WHERE r.`RoleName` = 'Chief Accountant';

-- Senior Accountant: operational accounting and snapshot creation, but not approval.
INSERT IGNORE INTO `RolePermissions` (`RoleId`, `PermissionId`, `AssignedBy`)
SELECT r.`RoleId`, p.`PermissionId`, 'SYSTEM'
FROM `Roles` r
JOIN `Permissions` p ON p.`PermissionCode` IN (
    'DASHBOARD_VIEW', 'COA_VIEW', 'FISCAL_PERIOD_VIEW',
    'JE_VIEW', 'JE_CREATE', 'JE_EDIT', 'GL_VIEW', 'TB_VIEW', 'TB_SNAPSHOT_CREATE'
)
WHERE r.`RoleName` = 'Senior Accountant';

-- Junior Accountant may prepare entries, but cannot post, reverse, close, or approve.
INSERT IGNORE INTO `RolePermissions` (`RoleId`, `PermissionId`, `AssignedBy`)
SELECT r.`RoleId`, p.`PermissionId`, 'SYSTEM'
FROM `Roles` r
JOIN `Permissions` p ON p.`PermissionCode` IN (
    'DASHBOARD_VIEW', 'COA_VIEW', 'FISCAL_PERIOD_VIEW',
    'JE_VIEW', 'JE_CREATE', 'GL_VIEW', 'TB_VIEW'
)
WHERE r.`RoleName` = 'Junior Accountant';

-- Auditor is read-only. Department Head and Cashier remain dashboard/request-only
-- until department-scoped data and their dedicated transaction workflows exist.
INSERT IGNORE INTO `RolePermissions` (`RoleId`, `PermissionId`, `AssignedBy`)
SELECT r.`RoleId`, p.`PermissionId`, 'SYSTEM'
FROM `Roles` r
JOIN `Permissions` p ON p.`PermissionCode` IN (
    'DASHBOARD_VIEW', 'COA_VIEW', 'FISCAL_PERIOD_VIEW', 'JE_VIEW', 'GL_VIEW', 'TB_VIEW'
)
WHERE r.`RoleName` = 'Auditor';

INSERT IGNORE INTO `RolePermissions` (`RoleId`, `PermissionId`, `AssignedBy`)
SELECT r.`RoleId`, p.`PermissionId`, 'SYSTEM'
FROM `Roles` r
JOIN `Permissions` p ON p.`PermissionCode` = 'DASHBOARD_VIEW'
WHERE r.`RoleName` IN ('Cashier', 'Department Head');

COMMIT;
