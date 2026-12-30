using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Backend.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261226160000_AddSearchIndexes")]
public sealed class AddSearchIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE EXTENSION IF NOT EXISTS pg_trgm;

            CREATE FUNCTION veyra_search_text(value text) RETURNS text
            LANGUAGE sql IMMUTABLE PARALLEL SAFE AS $$
                SELECT replace(replace(replace(lower(coalesce(value, '')), 'ё', 'е'),
                               'c++', 'cplusplus'), 'c#', 'csharp')
            $$;

            CREATE FUNCTION veyra_document(title text, details text) RETURNS tsvector
            LANGUAGE sql IMMUTABLE PARALLEL SAFE AS $$
                SELECT setweight(to_tsvector('simple', veyra_search_text(title)), 'A')
                    || setweight(to_tsvector('russian', veyra_search_text(title)), 'A')
                    || setweight(to_tsvector('english', veyra_search_text(title)), 'A')
                    || setweight(to_tsvector('simple', veyra_search_text(details)), 'D')
                    || setweight(to_tsvector('russian', veyra_search_text(details)), 'D')
                    || setweight(to_tsvector('english', veyra_search_text(details)), 'D')
            $$;

            CREATE INDEX "IX_Videos_Search" ON "Videos" USING gin (veyra_document("Title", "Description"))
                WHERE "Status" = 0 AND "Visibility" = 0;
            CREATE INDEX "IX_Videos_TitleTrgm" ON "Videos" USING gin (veyra_search_text("Title") gin_trgm_ops)
                WHERE "Status" = 0 AND "Visibility" = 0;
            CREATE INDEX "IX_Channels_Search" ON "Channels" USING gin
                (veyra_document("Name", "Slug" || ' ' || coalesce("Description", '')));
            CREATE INDEX "IX_Channels_NameTrgm" ON "Channels" USING gin (veyra_search_text("Name") gin_trgm_ops);
            CREATE INDEX "IX_Categories_Search" ON "Categories" USING gin (veyra_document("Name", "Description"));
            CREATE INDEX "IX_Categories_NameTrgm" ON "Categories" USING gin (veyra_search_text("Name") gin_trgm_ops);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX "IX_Categories_NameTrgm", "IX_Categories_Search",
                "IX_Channels_NameTrgm", "IX_Channels_Search", "IX_Videos_TitleTrgm", "IX_Videos_Search";
            DROP FUNCTION veyra_document(text, text);
            DROP FUNCTION veyra_search_text(text);
            """);
    }
}
