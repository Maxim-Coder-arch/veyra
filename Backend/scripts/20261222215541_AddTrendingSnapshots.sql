START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261222215541_AddTrendingSnapshots') THEN
    CREATE TABLE "TrendingSnapshots" (
        "Id" uuid NOT NULL,
        "AsOfUtc" timestamp with time zone NOT NULL,
        "ViewsAvailableSinceUtc" timestamp with time zone,
        "SubscriptionsAvailableSinceUtc" timestamp with time zone,
        CONSTRAINT "PK_TrendingSnapshots" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261222215541_AddTrendingSnapshots') THEN
    CREATE TABLE "TrendingEntries" (
        "SnapshotId" uuid NOT NULL,
        "PeriodHours" integer NOT NULL,
        "Type" integer NOT NULL,
        "Position" integer NOT NULL,
        "EntityId" uuid NOT NULL,
        "Score" double precision NOT NULL,
        "CurrentViews" bigint NOT NULL,
        "PreviousViews" bigint NOT NULL,
        "Commenters" bigint,
        "RepeatSignal" double precision,
        "NetSubscribers" bigint,
        "StartingSubscribers" bigint,
        "ActivePublications" integer,
        CONSTRAINT "PK_TrendingEntries" PRIMARY KEY ("SnapshotId", "PeriodHours", "Type", "Position"),
        CONSTRAINT "FK_TrendingEntries_TrendingSnapshots_SnapshotId" FOREIGN KEY ("SnapshotId") REFERENCES "TrendingSnapshots" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261222215541_AddTrendingSnapshots') THEN
    CREATE INDEX "IX_VideoViews_TrendingQualifiedAt" ON "VideoViews" ("QualifiedAt") WHERE "IsQualified" AND "QualifiedAt" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261222215541_AddTrendingSnapshots') THEN
    CREATE INDEX "IX_Comments_TrendingCreatedAt" ON "Comments" ("CreatedAt") WHERE NOT "IsDeleted";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261222215541_AddTrendingSnapshots') THEN
    CREATE UNIQUE INDEX "IX_TrendingSnapshots_AsOfUtc" ON "TrendingSnapshots" ("AsOfUtc");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261222215541_AddTrendingSnapshots') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261222215541_AddTrendingSnapshots', '9.0.23');
    END IF;
END $EF$;
COMMIT;
