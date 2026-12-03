-- =============================================
-- Author:		jijo
-- ALTER date: 03/12/2026
-- Description:	DEV-11 (limite 1) : sessions de l'API. Table REQSESSIONAPI : une ligne par connexion reussie (pvgLogin).
--              Le jeton remis au navigateur n'est JAMAIS stocke : seule son empreinte SHA-256 (hexadecimal) l'est, comme pour les
--              jetons de reinitialisation du mot de passe (REQREINITMOTDEPASSE). Aucune cle etrangere : une session n'empeche
--              aucune operation sur REQCOMPTEUTILISATEUR.
--              Script RELANCABLE (idempotent). L'API cree elle-meme cette table au premier usage si ce script n'a pas ete joue :
--              le jouer avant la livraison reste recommande (droits SQL de l'utilisateur de l'API).
--              Nettoyage : l'API purge les sessions expirees a chaque connexion. Purge manuelle possible :
--              DELETE FROM dbo.REQSESSIONAPI WHERE SE_DATEEXPIRATION < GETDATE();
--              Retour arriere : DROP TABLE dbo.REQSESSIONAPI; (et mettre Auth__Mode = Off pour desactiver la protection)
-- =============================================
--03/12/2026 jijo debut
IF OBJECT_ID(N'dbo.REQSESSIONAPI', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.REQSESSIONAPI
    (
        SE_JETONHASH             varchar(64)   NOT NULL,   -- SHA-256 (hex) du jeton ; le jeton lui-meme n'est jamais stocke
        CU_CODECOMPTEUTULISATEUR decimal(35,0) NOT NULL,   -- compte connecte
        SE_DATECREATION          datetime      NOT NULL CONSTRAINT DF_REQSESSIONAPI_CREATION DEFAULT (GETDATE()),
        SE_DATEEXPIRATION        datetime      NOT NULL,   -- limite absolue (Auth:DureeMaxHeures, defaut 12 h)
        SE_DERNIEREACTIVITE      datetime      NOT NULL CONSTRAINT DF_REQSESSIONAPI_ACTIVITE DEFAULT (GETDATE()), -- limite d'inactivite (Auth:InactiviteMinutes, defaut 120 min)
        SE_ADRESSEIP             varchar(64)   NULL,
        CONSTRAINT PK_REQSESSIONAPI PRIMARY KEY (SE_JETONHASH)
    );
    CREATE INDEX IX_REQSESSIONAPI_COMPTE ON dbo.REQSESSIONAPI (CU_CODECOMPTEUTULISATEUR);
END
--03/12/2026 jijo fin
GO
