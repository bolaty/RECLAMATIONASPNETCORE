-- DEV-08 : journal des actions et commentaires du circuit de traitement (04/12/2026 jijo)
-- Relancable sans risque. La meme definition est creee automatiquement par l'API (CircuitService.AssurerTables) si le script n'est pas joue.
-- Textes chiffres comme les autres commentaires (ENCRYPTBYPASSPHRASE).
IF OBJECT_ID(N'dbo.REQCIRCUITJOURNAL', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.REQCIRCUITJOURNAL
    (
        CJ_ID           bigint IDENTITY(1,1) NOT NULL,
        RQ_CODEREQUETE  decimal(35,0)        NOT NULL,
        AT_INDEXETAPE   decimal(35,0)        NULL,      -- ligne d'etape concernee
        CJ_TYPE         char(1)              NOT NULL,  -- C commentaire, S transmission, V validation, R rejet, K cloture, N non recevable, L resultat pris en compte
        CJ_LIBELLE      varchar(120)         NOT NULL,
        CU_AUTEUR       decimal(35,0)        NOT NULL,
        CU_DESTINATAIRE decimal(35,0)        NULL,
        CJ_TEXTE        varbinary(8000)      NULL,
        CJ_DATE         datetime             NOT NULL CONSTRAINT DF_REQCIRCUITJOURNAL_DATE DEFAULT (GETDATE()),
        CONSTRAINT PK_REQCIRCUITJOURNAL PRIMARY KEY (CJ_ID)
    );
    CREATE INDEX IX_REQCIRCUITJOURNAL_REQUETE ON dbo.REQCIRCUITJOURNAL (RQ_CODEREQUETE);
END
GO
