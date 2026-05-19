-- =============================================================
-- CateringApp (Yummy-Yey) – complete database initialization
-- Generated: 2026-05-18
-- Reflects all three EF Core migrations:
--   20260417125247_InitialCreate
--   20260518090054_AddCategoryToCaterer
--   20260518093047_AddChatMessages
--
-- Safe to run multiple times: every object is guarded by
-- IF NOT EXISTS so re-running causes no errors or data loss.
-- =============================================================

USE master;
GO

-- ── Create database if absent ──────────────────────────────
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = N'CateringAppDb')
    CREATE DATABASE [CateringAppDb];
GO

USE [CateringAppDb];
GO

-- =============================================================
-- ASP.NET Identity tables
-- =============================================================

-- 1. AspNetRoles
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetRoles' AND type = 'U')
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id]               nvarchar(450) NOT NULL,
        [Name]             nvarchar(256) NULL,
        [NormalizedName]   nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );

    CREATE UNIQUE INDEX [RoleNameIndex]
        ON [AspNetRoles] ([NormalizedName])
        WHERE [NormalizedName] IS NOT NULL;
END
GO

-- 2. AspNetUsers  (ApplicationUser – extends IdentityUser)
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetUsers' AND type = 'U')
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id]                   nvarchar(450)  NOT NULL,
        -- ApplicationUser custom fields
        [FullName]             nvarchar(max)  NOT NULL,
        [Address]              nvarchar(max)  NULL,
        [Latitude]             float          NULL,
        [Longitude]            float          NULL,
        [CreatedAt]            datetime2      NOT NULL,
        [IsActive]             bit            NOT NULL,
        -- IdentityUser standard fields
        [UserName]             nvarchar(256)  NULL,
        [NormalizedUserName]   nvarchar(256)  NULL,
        [Email]                nvarchar(256)  NULL,
        [NormalizedEmail]      nvarchar(256)  NULL,
        [EmailConfirmed]       bit            NOT NULL,
        [PasswordHash]         nvarchar(max)  NULL,
        [SecurityStamp]        nvarchar(max)  NULL,
        [ConcurrencyStamp]     nvarchar(max)  NULL,
        [PhoneNumber]          nvarchar(max)  NULL,
        [PhoneNumberConfirmed] bit            NOT NULL,
        [TwoFactorEnabled]     bit            NOT NULL,
        [LockoutEnd]           datetimeoffset NULL,
        [LockoutEnabled]       bit            NOT NULL,
        [AccessFailedCount]    int            NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );

    CREATE INDEX [EmailIndex]
        ON [AspNetUsers] ([NormalizedEmail]);

    CREATE UNIQUE INDEX [UserNameIndex]
        ON [AspNetUsers] ([NormalizedUserName])
        WHERE [NormalizedUserName] IS NOT NULL;
END
GO

-- 3. AspNetRoleClaims
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetRoleClaims' AND type = 'U')
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id]         int           NOT NULL IDENTITY(1,1),
        [RoleId]     nvarchar(450) NOT NULL,
        [ClaimType]  nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId]
            FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id])
            ON DELETE CASCADE
    );

    CREATE INDEX [IX_AspNetRoleClaims_RoleId]
        ON [AspNetRoleClaims] ([RoleId]);
END
GO

-- 4. AspNetUserClaims
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetUserClaims' AND type = 'U')
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id]         int           NOT NULL IDENTITY(1,1),
        [UserId]     nvarchar(450) NOT NULL,
        [ClaimType]  nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
            ON DELETE CASCADE
    );

    CREATE INDEX [IX_AspNetUserClaims_UserId]
        ON [AspNetUserClaims] ([UserId]);
END
GO

-- 5. AspNetUserLogins
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetUserLogins' AND type = 'U')
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider]       nvarchar(450) NOT NULL,
        [ProviderKey]         nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId]              nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
            ON DELETE CASCADE
    );

    CREATE INDEX [IX_AspNetUserLogins_UserId]
        ON [AspNetUserLogins] ([UserId]);
END
GO

-- 6. AspNetUserRoles
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetUserRoles' AND type = 'U')
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId]
            FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id])
            ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
            ON DELETE CASCADE
    );

    CREATE INDEX [IX_AspNetUserRoles_RoleId]
        ON [AspNetUserRoles] ([RoleId]);
END
GO

-- 7. AspNetUserTokens
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetUserTokens' AND type = 'U')
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId]        nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name]          nvarchar(450) NOT NULL,
        [Value]         nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
            ON DELETE CASCADE
    );
END
GO

-- =============================================================
-- Custom application tables
-- =============================================================

-- 8. Logs
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Logs' AND type = 'U')
BEGIN
    CREATE TABLE [Logs] (
        [Id]        int           NOT NULL IDENTITY(1,1),
        [UserId]    nvarchar(max) NULL,
        [Action]    nvarchar(max) NOT NULL,
        [Details]   nvarchar(max) NULL,
        [IpAddress] nvarchar(max) NULL,
        [Level]     nvarchar(max) NOT NULL,
        [CreatedAt] datetime2     NOT NULL,
        CONSTRAINT [PK_Logs] PRIMARY KEY ([Id])
    );
END
GO

-- 9. Caterers
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Caterers' AND type = 'U')
BEGIN
    CREATE TABLE [Caterers] (
        [Id]              int           NOT NULL IDENTITY(1,1),
        [UserId]          nvarchar(450) NOT NULL,
        [BusinessName]    nvarchar(max) NOT NULL,
        [Description]     nvarchar(max) NULL,
        [LogoUrl]         nvarchar(max) NULL,
        [Address]         nvarchar(max) NULL,
        [Latitude]        float         NOT NULL,
        [Longitude]       float         NOT NULL,
        [ServiceRadiusKm] float         NOT NULL,
        [IsApproved]      bit           NOT NULL,
        [CreatedAt]       datetime2     NOT NULL,
        [Category]        nvarchar(max) NULL,   -- added by migration AddCategoryToCaterer
        CONSTRAINT [PK_Caterers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Caterers_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
            ON DELETE NO ACTION   -- DeleteBehavior.Restrict
    );

    CREATE INDEX [IX_Caterers_UserId]
        ON [Caterers] ([UserId]);
END
GO

-- 10. MenuItems
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'MenuItems' AND type = 'U')
BEGIN
    CREATE TABLE [MenuItems] (
        [Id]          int           NOT NULL IDENTITY(1,1),
        [CatererId]   int           NOT NULL,
        [Name]        nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        [BasePrice]   decimal(18,2) NOT NULL,
        [ImageUrl]    nvarchar(max) NULL,
        [IsAvailable] bit           NOT NULL,
        [CreatedAt]   datetime2     NOT NULL,
        CONSTRAINT [PK_MenuItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MenuItems_Caterers_CatererId]
            FOREIGN KEY ([CatererId]) REFERENCES [Caterers] ([Id])
            ON DELETE CASCADE
    );

    CREATE INDEX [IX_MenuItems_CatererId]
        ON [MenuItems] ([CatererId]);
END
GO

-- 11. CustomizationGroups
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'CustomizationGroups' AND type = 'U')
BEGIN
    CREATE TABLE [CustomizationGroups] (
        [Id]            int           NOT NULL IDENTITY(1,1),
        [MenuItemId]    int           NOT NULL,
        [GroupName]     nvarchar(max) NOT NULL,
        [IsRequired]    bit           NOT NULL,
        [IsMultiSelect] bit           NOT NULL,
        CONSTRAINT [PK_CustomizationGroups] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomizationGroups_MenuItems_MenuItemId]
            FOREIGN KEY ([MenuItemId]) REFERENCES [MenuItems] ([Id])
            ON DELETE CASCADE
    );

    CREATE INDEX [IX_CustomizationGroups_MenuItemId]
        ON [CustomizationGroups] ([MenuItemId]);
END
GO

-- 12. CustomizationOptions
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'CustomizationOptions' AND type = 'U')
BEGIN
    CREATE TABLE [CustomizationOptions] (
        [Id]            int           NOT NULL IDENTITY(1,1),
        [GroupId]       int           NOT NULL,
        [OptionName]    nvarchar(max) NOT NULL,
        [PriceModifier] decimal(18,2) NOT NULL,
        [IsRemovable]   bit           NOT NULL,
        CONSTRAINT [PK_CustomizationOptions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomizationOptions_CustomizationGroups_GroupId]
            FOREIGN KEY ([GroupId]) REFERENCES [CustomizationGroups] ([Id])
            ON DELETE CASCADE
    );

    CREATE INDEX [IX_CustomizationOptions_GroupId]
        ON [CustomizationOptions] ([GroupId]);
END
GO

-- 13. Orders
-- Note: both FK_Orders_AspNetUsers_UserId and FK_Orders_Caterers_CatererId are CASCADE.
-- Deleting a User cascades to their Orders; deleting a Caterer also cascades to their Orders.
-- The Caterer → User FK is NO ACTION (Restrict) which prevents a User deletion from
-- cascading further to Caterers, avoiding a multi-path cascade cycle.
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Orders' AND type = 'U')
BEGIN
    CREATE TABLE [Orders] (
        [Id]              int           NOT NULL IDENTITY(1,1),
        [UserId]          nvarchar(450) NOT NULL,
        [CatererId]       int           NOT NULL,
        [Status]          int           NOT NULL,  -- OrderStatus enum stored as int
        [TotalAmount]     decimal(18,2) NOT NULL,
        [DeliveryAddress] nvarchar(max) NULL,
        [CreatedAt]       datetime2     NOT NULL,
        [UpdatedAt]       datetime2     NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Orders_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
            ON DELETE CASCADE,
        CONSTRAINT [FK_Orders_Caterers_CatererId]
            FOREIGN KEY ([CatererId]) REFERENCES [Caterers] ([Id])
            ON DELETE CASCADE
    );

    CREATE INDEX [IX_Orders_UserId]
        ON [Orders] ([UserId]);

    CREATE INDEX [IX_Orders_CatererId]
        ON [Orders] ([CatererId]);
END
GO

-- 14. OrderItems
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'OrderItems' AND type = 'U')
BEGIN
    CREATE TABLE [OrderItems] (
        [Id]              int           NOT NULL IDENTITY(1,1),
        [OrderId]         int           NOT NULL,
        [MenuItemId]      int           NOT NULL,
        [Quantity]        int           NOT NULL,
        [UnitPrice]       decimal(18,2) NOT NULL,
        [SelectedOptions] nvarchar(max) NULL,  -- JSON array of chosen CustomizationOption names
        CONSTRAINT [PK_OrderItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderItems_Orders_OrderId]
            FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id])
            ON DELETE NO ACTION,   -- DeleteBehavior.Restrict
        CONSTRAINT [FK_OrderItems_MenuItems_MenuItemId]
            FOREIGN KEY ([MenuItemId]) REFERENCES [MenuItems] ([Id])
            ON DELETE NO ACTION    -- DeleteBehavior.Restrict
    );

    CREATE INDEX [IX_OrderItems_OrderId]
        ON [OrderItems] ([OrderId]);

    CREATE INDEX [IX_OrderItems_MenuItemId]
        ON [OrderItems] ([MenuItemId]);
END
GO

-- 15. Ratings
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Ratings' AND type = 'U')
BEGIN
    CREATE TABLE [Ratings] (
        [Id]         int           NOT NULL IDENTITY(1,1),
        [UserId]     nvarchar(450) NOT NULL,
        [OrderId]    int           NOT NULL,
        [MenuItemId] int           NULL,   -- NULL when rating a caterer overall
        [CatererId]  int           NULL,   -- NULL when rating a specific menu item
        [Score]      int           NOT NULL,
        [Comment]    nvarchar(max) NULL,
        [CreatedAt]  datetime2     NOT NULL,
        CONSTRAINT [PK_Ratings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Ratings_AspNetUsers_UserId]
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
            ON DELETE NO ACTION,   -- DeleteBehavior.Restrict
        CONSTRAINT [FK_Ratings_Orders_OrderId]
            FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id])
            ON DELETE NO ACTION,   -- DeleteBehavior.Restrict
        CONSTRAINT [FK_Ratings_MenuItems_MenuItemId]
            FOREIGN KEY ([MenuItemId]) REFERENCES [MenuItems] ([Id]),   -- DeleteBehavior.NoAction (default)
        CONSTRAINT [FK_Ratings_Caterers_CatererId]
            FOREIGN KEY ([CatererId]) REFERENCES [Caterers] ([Id])      -- DeleteBehavior.NoAction (default)
    );

    CREATE INDEX [IX_Ratings_UserId]
        ON [Ratings] ([UserId]);

    CREATE INDEX [IX_Ratings_OrderId]
        ON [Ratings] ([OrderId]);

    CREATE INDEX [IX_Ratings_MenuItemId]
        ON [Ratings] ([MenuItemId]);

    CREATE INDEX [IX_Ratings_CatererId]
        ON [Ratings] ([CatererId]);

    -- Prevents a user from rating the same (order, menuItem, caterer) combination twice.
    -- Filter limits the unique constraint to rows where both nullable FKs are populated.
    CREATE UNIQUE INDEX [IX_Ratings_UserId_OrderId_MenuItemId_CatererId]
        ON [Ratings] ([UserId], [OrderId], [MenuItemId], [CatererId])
        WHERE [MenuItemId] IS NOT NULL AND [CatererId] IS NOT NULL;
END
GO

-- 16. ChatMessages
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'ChatMessages' AND type = 'U')
BEGIN
    CREATE TABLE [ChatMessages] (
        [Id]         int           NOT NULL IDENTITY(1,1),
        [OrderId]    int           NOT NULL,
        [SenderId]   nvarchar(max) NOT NULL,
        [SenderName] nvarchar(max) NOT NULL,
        [Message]    nvarchar(max) NOT NULL,
        [SentAt]     datetime2     NOT NULL,
        CONSTRAINT [PK_ChatMessages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChatMessages_Orders_OrderId]
            FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id])
            ON DELETE CASCADE
    );

    CREATE INDEX [IX_ChatMessages_OrderId]
        ON [ChatMessages] ([OrderId]);
END
GO

-- =============================================================
-- EF Core migrations history table
-- Populating this prevents 'dotnet ef database update' from
-- trying to re-run migrations that this script already applied.
-- =============================================================
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = '__EFMigrationsHistory' AND type = 'U')
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId]    nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32)  NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20260417125247_InitialCreate')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20260417125247_InitialCreate', '10.0.5');

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20260518090054_AddCategoryToCaterer')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20260518090054_AddCategoryToCaterer', '10.0.5');

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20260518093047_AddChatMessages')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20260518093047_AddChatMessages', '10.0.5');
GO

-- =============================================================
-- Seed data: application roles
-- (The admin user account is created by RoleSeeder on first
--  app startup because ASP.NET Identity must hash the password.)
-- =============================================================
IF NOT EXISTS (SELECT 1 FROM [AspNetRoles] WHERE [NormalizedName] = 'ADMIN')
    INSERT INTO [AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
    VALUES (NEWID(), 'Admin', 'ADMIN', NEWID());

IF NOT EXISTS (SELECT 1 FROM [AspNetRoles] WHERE [NormalizedName] = 'CATERER')
    INSERT INTO [AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
    VALUES (NEWID(), 'Caterer', 'CATERER', NEWID());

IF NOT EXISTS (SELECT 1 FROM [AspNetRoles] WHERE [NormalizedName] = 'USER')
    INSERT INTO [AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
    VALUES (NEWID(), 'User', 'USER', NEWID());
GO

PRINT 'CateringAppDb initialized successfully.';
GO
