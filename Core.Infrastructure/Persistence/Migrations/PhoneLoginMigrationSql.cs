namespace Core.Infrastructure.Persistence.Migrations;

/// <summary>
/// The data steps of the <c>AddPhoneLogin</c> migration, kept as plain SQL constants so a test can run them on production-shaped rows.
/// Both are one statement each (no temp tables), so they work whether or not the migration runs in a transaction.
/// </summary>
public static class PhoneLoginMigrationSql
{
    /// <summary>
    /// A deleted account no longer holds a confirmed number: it cannot sign in and must not block a living account from confirming
    /// the same number. Logged as <c>User / PhoneUnconfirmed</c> (reason <c>accountDeleted</c>), never with the number itself.
    /// </summary>
    public const string ClearDeletedAccounts = """
        WITH cleared AS (
            UPDATE "PhoneNumbers" p
               SET "IsVerified" = FALSE, "VerifiedAt" = NULL
              FROM "Users" u
             WHERE u."Id" = p."UserId" AND u."IsDeleted" AND p."IsVerified"
            RETURNING p."Id", p."UserId"
        )
        INSERT INTO activity_logs ("Id", "UserId", "WorkspaceId", "EntityType", "EntityId", "Action", "IpAddress", "UserAgent", "Metadata", "CreatedAt")
        SELECT gen_random_uuid(), NULL, NULL, 'User', c."UserId", 'PhoneUnconfirmed', NULL, NULL,
               jsonb_build_object('phoneNumberId', c."Id", 'reason', 'accountDeleted'), now()
        FROM cleared c;
        """;

    /// <summary>
    /// Gives every confirmed number its E.164 value (the same rules as <c>WhatsAppAddress.TryNormalize</c>: spaces, dots, brackets
    /// and dashes dropped, a plus or <c>00</c> means the number is already international, otherwise the dial code is prefixed and the
    /// national trunk zero dropped, 8 to 15 digits, never a leading zero) and resolves duplicates: of all confirmed rows sharing a
    /// value the one that keeps it is, in order, the number an account's SMS or WhatsApp two-factor delivers to (so no one loses the
    /// number their MFA uses, if possible), then the OLDEST confirmation, then the oldest row. Every other row becomes unconfirmed
    /// (flag, time and value cleared) and is logged as <c>User / PhoneUnconfirmed</c> with reason <c>duplicateConfirmedNumber</c>,
    /// the last four digits and whether it was that account's MFA number. A confirmed number that cannot be normalised keeps its
    /// confirmation (SMS two-factor still reaches it) but holds no value, so it cannot be a sign-in identifier.
    /// Not reversible: the cleared confirmations are not restored by <c>Down</c>.
    /// </summary>
    public const string NormalizeAndResolveDuplicates = """
        WITH confirmed AS (
            SELECT p."Id", p."UserId", p."CreatedAt", p."VerifiedAt",
                   regexp_replace(btrim(p."Number"), '^whatsapp:[ ]*', '', 'i') AS num,
                   regexp_replace(btrim(coalesce(p."DialCode", '')), '^whatsapp:[ ]*', '', 'i') AS dial,
                   coalesce(row_number() OVER (PARTITION BY p."UserId" ORDER BY p."CreatedAt", p."Id") = 1
                            AND (m."IsSmsMfaEnabled" OR m."IsWhatsAppMfaEnabled"), FALSE) AS mfa_in_use
              FROM "PhoneNumbers" p
              LEFT JOIN "MfaSettings" m ON m."UserId" = p."UserId"
             WHERE p."IsVerified"
        ), parsed AS (
            SELECT c.*,
                   left(c.num, 1) = '+' AS has_plus,
                   regexp_replace(c.num, '[ .()+-]', '', 'g') AS n,
                   regexp_replace(c.dial, '[ .()+-]', '', 'g') AS d
              FROM confirmed c
        ), digits AS (
            SELECT p.*,
                   CASE
                       WHEN p.n !~ '^[0-9]+$' THEN NULL
                       WHEN p.has_plus THEN p.n
                       WHEN p.n LIKE '00%' THEN substr(p.n, 3)
                       WHEN p.d !~ '^[0-9]+$' THEN NULL
                       ELSE (CASE WHEN p.d LIKE '00%' THEN substr(p.d, 3) ELSE p.d END) || ltrim(p.n, '0')
                   END AS dg
              FROM parsed p
        ), valid AS (
            SELECT d.*, '+' || d.dg AS e164
              FROM digits d
             WHERE d.dg IS NOT NULL AND length(d.dg) BETWEEN 8 AND 15 AND left(d.dg, 1) <> '0'
        ), ranked AS (
            SELECT v."Id", v."UserId", v.e164, v.mfa_in_use,
                   row_number() OVER (PARTITION BY v.e164 ORDER BY v.mfa_in_use DESC, v."VerifiedAt" NULLS LAST, v."CreatedAt", v."Id") AS rk
              FROM valid v
        ), losers AS (
            UPDATE "PhoneNumbers" p
               SET "IsVerified" = FALSE, "VerifiedAt" = NULL, "NormalizedNumber" = NULL
              FROM ranked r
             WHERE r."Id" = p."Id" AND r.rk > 1
            RETURNING p."Id", p."UserId", r.e164, r.mfa_in_use
        ), winners AS (
            UPDATE "PhoneNumbers" p
               SET "NormalizedNumber" = r.e164
              FROM ranked r
             WHERE r."Id" = p."Id" AND r.rk = 1
            RETURNING p."Id"
        )
        INSERT INTO activity_logs ("Id", "UserId", "WorkspaceId", "EntityType", "EntityId", "Action", "IpAddress", "UserAgent", "Metadata", "CreatedAt")
        SELECT gen_random_uuid(), NULL, NULL, 'User', l."UserId", 'PhoneUnconfirmed', NULL, NULL,
               jsonb_build_object('phoneNumberId', l."Id", 'reason', 'duplicateConfirmedNumber',
                                  'last4', right(l.e164, 4), 'mfaAffected', l.mfa_in_use), now()
          FROM losers l;
        """;
}
