-- Run after 10_AccessControl.sql. Existing users retain their current passwords.
SET @sql = IF(
    EXISTS(SELECT 1 FROM information_schema.columns
           WHERE table_schema = DATABASE() AND table_name = 'Users' AND column_name = 'MustChangePassword'),
    'SELECT 1',
    'ALTER TABLE `Users` ADD COLUMN `MustChangePassword` BOOLEAN NOT NULL DEFAULT 0'
);
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

INSERT INTO `Permissions` (`PermissionCode`, `PermissionName`, `Module`, `ActionType`, `Description`, `IsActive`)
VALUES ('USER_CREATE', 'Create users', 'SECURITY', 'CREATE', 'Create roleless user accounts', 1)
ON DUPLICATE KEY UPDATE
    `PermissionName` = VALUES(`PermissionName`),
    `Module` = VALUES(`Module`),
    `ActionType` = VALUES(`ActionType`),
    `Description` = VALUES(`Description`),
    `IsActive` = 1;

INSERT INTO `RolePermissions` (`RoleId`, `PermissionId`, `AssignedBy`)
SELECT r.`RoleId`, p.`PermissionId`, 'SYSTEM'
FROM `Roles` r
JOIN `Permissions` p ON p.`PermissionCode` = 'USER_CREATE'
WHERE r.`RoleName` = 'Super Admin'
  AND NOT EXISTS (
      SELECT 1 FROM `RolePermissions` rp
      WHERE rp.`RoleId` = r.`RoleId` AND rp.`PermissionId` = p.`PermissionId`
  );

SELECT CASE
    WHEN EXISTS (
        SELECT 1 FROM `Roles` r
        JOIN `RolePermissions` rp ON rp.`RoleId` = r.`RoleId`
        JOIN `Permissions` p ON p.`PermissionId` = rp.`PermissionId`
        WHERE r.`RoleName` = 'Super Admin' AND r.`IsActive` = 1
          AND p.`PermissionCode` = 'USER_CREATE' AND p.`IsActive` = 1
    ) THEN 'USER_CREATE granted to Super Admin'
    ELSE 'ERROR: active Super Admin role or USER_CREATE permission not found'
END AS `MigrationResult`;
