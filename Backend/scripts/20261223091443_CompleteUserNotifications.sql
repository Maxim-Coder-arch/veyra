START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    ALTER TABLE "Videos" ADD "PublicationNotificationAt" timestamp with time zone;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    CREATE TABLE "UserNotifications" (
        "Id" uuid NOT NULL,
        "RecipientId" uuid NOT NULL,
        "EventId" uuid NOT NULL,
        "Kind" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "ActorId" uuid,
        "VideoId" uuid,
        "CommentId" uuid,
        "ChannelId" uuid,
        "InApp" boolean NOT NULL,
        "ReadAt" timestamp with time zone,
        "DeletedAt" timestamp with time zone,
        "EmailDueAt" timestamp with time zone,
        "EmailAttempts" integer NOT NULL,
        CONSTRAINT "PK_UserNotifications" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserNotifications_Channels_ChannelId" FOREIGN KEY ("ChannelId") REFERENCES "Channels" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserNotifications_Comments_CommentId" FOREIGN KEY ("CommentId") REFERENCES "Comments" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserNotifications_User_ActorId" FOREIGN KEY ("ActorId") REFERENCES "User" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserNotifications_User_RecipientId" FOREIGN KEY ("RecipientId") REFERENCES "User" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserNotifications_Videos_VideoId" FOREIGN KEY ("VideoId") REFERENCES "Videos" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    CREATE INDEX "IX_UserNotifications_ActorId" ON "UserNotifications" ("ActorId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    CREATE INDEX "IX_UserNotifications_ChannelId" ON "UserNotifications" ("ChannelId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    CREATE INDEX "IX_UserNotifications_CommentId" ON "UserNotifications" ("CommentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    CREATE INDEX "IX_UserNotifications_EmailDueAt" ON "UserNotifications" ("EmailDueAt") WHERE "EmailDueAt" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    CREATE INDEX "IX_UserNotifications_RecipientId_CreatedAt_Id" ON "UserNotifications" ("RecipientId", "CreatedAt", "Id") WHERE "InApp" AND "DeletedAt" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    CREATE UNIQUE INDEX "IX_UserNotifications_RecipientId_Kind_EventId" ON "UserNotifications" ("RecipientId", "Kind", "EventId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    CREATE INDEX "IX_UserNotifications_Unread" ON "UserNotifications" ("RecipientId") WHERE "InApp" AND "DeletedAt" IS NULL AND "ReadAt" IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    CREATE INDEX "IX_UserNotifications_VideoId" ON "UserNotifications" ("VideoId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223091443_CompleteUserNotifications') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261223091443_CompleteUserNotifications', '9.0.23');
    END IF;
END $EF$;
COMMIT;
