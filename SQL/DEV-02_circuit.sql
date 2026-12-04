-- =============================================
-- Author:      jijo
-- Create date: 03/12/2026
-- Description: DEV-02 : circuit de traitement des reclamations PARAMETRABLE (mode activable / desactivable).
--              Cree les tables de definition du circuit (roles, roles par compte, role de chaque etape, transitions),
--              ajoute a REQREQUETEETAPE les colonnes « attribue par » et « statut de l'etape », cree le parametre CIRCT
--              (O = circuit actif, N = fonctionnement habituel ; defaut N) et seme le circuit du schema client
--              (« PROCESSUS DE GESTION DES RECLAMATIONS »). Script relancable : ne remplace jamais un circuit deja saisi.
--              Aucun objet existant n'est modifie (tables nouvelles + 2 colonnes NULL).
-- =============================================

IF OBJECT_ID(N'dbo.REQCIRCUITROLE', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.REQCIRCUITROLE (
        CR_CODE        varchar(20)  NOT NULL,
        CR_LIBELLE     varchar(120) NOT NULL,
        CR_OBSERVATEUR char(1)      NOT NULL CONSTRAINT DF_REQCIRCUITROLE_OBS DEFAULT ('N'),
        CR_ORDRE       int          NOT NULL CONSTRAINT DF_REQCIRCUITROLE_ORDRE DEFAULT (0),
        CONSTRAINT PK_REQCIRCUITROLE PRIMARY KEY (CR_CODE)
    );
END
GO

IF OBJECT_ID(N'dbo.REQCIRCUITROLECOMPTE', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.REQCIRCUITROLECOMPTE (
        CR_CODE                  varchar(20)   NOT NULL,
        CU_CODECOMPTEUTULISATEUR decimal(35,0) NOT NULL,
        CONSTRAINT PK_REQCIRCUITROLECOMPTE PRIMARY KEY (CR_CODE, CU_CODECOMPTEUTULISATEUR)
    );
    CREATE INDEX IX_REQCIRCUITROLECOMPTE_COMPTE ON dbo.REQCIRCUITROLECOMPTE (CU_CODECOMPTEUTULISATEUR);
END
GO

IF OBJECT_ID(N'dbo.REQCIRCUITETAPE', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.REQCIRCUITETAPE (
        RE_CODEETAPE bigint      NOT NULL,   -- etape de REQREQUETEPARETAPE
        CR_CODE      varchar(20) NOT NULL,   -- role qui execute l'etape
        CONSTRAINT PK_REQCIRCUITETAPE PRIMARY KEY (RE_CODEETAPE)
    );
END
GO

IF OBJECT_ID(N'dbo.REQCIRCUITTRANSITION', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.REQCIRCUITTRANSITION (
        CT_ID         int IDENTITY(1,1) NOT NULL,
        CT_ORDRE      int          NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_ORDRE DEFAULT (0),
        CT_SOURCE     bigint       NULL,      -- etape d'ou l'on part ; NULL = debut du circuit (requete enregistree, pas encore orientee)
        CT_ACTION     char(1)      NOT NULL,  -- S = soumettre / transmettre, V = valider, R = rejeter
        CT_ACTEUR     char(1)      NOT NULL,  -- E = celui qui execute l'etape, A = celui qui l'a attribuee, R = un compte ayant CT_ROLEACTEUR (debut)
        CT_ROLEACTEUR varchar(20)  NULL,
        CT_LIBELLE    varchar(120) NOT NULL,  -- texte du bouton
        CT_CIBLE      bigint       NULL,      -- etape ouverte ensuite ; NULL = aucune nouvelle etape
        CT_CLOTURE    char(1)      NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_CLOT DEFAULT ('N'), -- O = clot la requete
        CT_DEST       char(1)      NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_DEST DEFAULT ('C'), -- C = choisi par l'acteur, A = l'attribuant, P = la personne qui a execute CT_ETAPEREF
        CT_ETAPEREF   bigint       NULL,
        CT_ROLEDEST   varchar(20)  NULL,      -- pour C : role que doit avoir le destinataire
        CT_MOTIF      char(1)      NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_MOTIF DEFAULT ('N'), -- O = commentaire obligatoire
        CT_ACTIF      char(1)      NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_ACTIF DEFAULT ('O'),
        CONSTRAINT PK_REQCIRCUITTRANSITION PRIMARY KEY (CT_ID)
    );
END
GO

-- Colonnes ajoutees a l'etape : qui l'a attribuee et ou elle en est
IF COL_LENGTH('dbo.REQREQUETEETAPE', 'AT_ATTRIBUEUR') IS NULL
    ALTER TABLE dbo.REQREQUETEETAPE ADD AT_ATTRIBUEUR decimal(35,0) NULL;
GO
IF COL_LENGTH('dbo.REQREQUETEETAPE', 'AT_STATUT') IS NULL
    ALTER TABLE dbo.REQREQUETEETAPE ADD AT_STATUT varchar(10) NULL;   -- EN_COURS, SOUMISE, VALIDEE, REJETEE, TERMINEE (NULL = ligne anterieure au circuit)
GO

-- Parametre : circuit actif ? (desactive par defaut)
IF NOT EXISTS (SELECT 1 FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'CIRCT' AND SO_CODESOCIETE = '0001')
    INSERT INTO dbo.PARAMETRE (PP_CODEPARAMETRE, SO_CODESOCIETE, PP_LIBELLE, PP_BORNEMIN, PP_BORNEMAX, PP_MONTANTMINI, PP_MONTANTMAXI, PP_TAUX, PP_MONTANT, PP_VALEUR, PL_CODENUMCOMPTE, PP_AFFICHER)
    VALUES ('CIRCT', '0001', 'CIRCUIT DE TRAITEMENT DES RECLAMATIONS ACTIVE (O/N) : O = SUIT LE CIRCUIT DEFINI, N = FONCTIONNEMENT HABITUEL', 0, 0, 0, 0, 0, 0, 'N', 0, 'N');
GO

-- Circuit du schema client (seulement si rien n'est encore defini)
IF NOT EXISTS (SELECT 1 FROM dbo.REQCIRCUITROLE)
BEGIN
    INSERT INTO dbo.REQCIRCUITROLE (CR_CODE, CR_LIBELLE, CR_OBSERVATEUR, CR_ORDRE) VALUES
        ('CHARGE',      N'Chargé de réclamation', 'N', 1),
        ('RRC',         N'Responsable de la relation client en charge du traitement des réclamations', 'N', 2),
        ('DIRECTEUR',   N'Directeur', 'N', 3),
        ('AGENT',       N'Agent', 'N', 4),
        ('RISQUE',      N'Responsable Risque et Conformité', 'N', 5),
        ('OBSERVATEUR', N'Directeur Commercial Marketing et Communication (acteur externe de contrôle)', 'O', 6);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.REQCIRCUITETAPE)
BEGIN
    -- Etapes existantes : 1 ANALYSE, 2 ETUDE, 4 TRAITEMENT, 5 VERIFICATION, 6 VALIDATION (REQREQUETEPARETAPE)
    INSERT INTO dbo.REQCIRCUITETAPE (RE_CODEETAPE, CR_CODE)
    SELECT E.RE_CODEETAPE, X.CR_CODE
    FROM dbo.REQREQUETEPARETAPE E
    JOIN (VALUES (1, 'RRC'), (2, 'DIRECTEUR'), (4, 'AGENT'), (5, 'RISQUE'), (6, 'RRC')) AS X (RE_CODEETAPE, CR_CODE) ON X.RE_CODEETAPE = E.RE_CODEETAPE;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.REQCIRCUITTRANSITION)
BEGIN
    INSERT INTO dbo.REQCIRCUITTRANSITION (CT_ORDRE, CT_SOURCE, CT_ACTION, CT_ACTEUR, CT_ROLEACTEUR, CT_LIBELLE, CT_CIBLE, CT_CLOTURE, CT_DEST, CT_ETAPEREF, CT_ROLEDEST, CT_MOTIF) VALUES
        (10, NULL, 'S', 'R', 'CHARGE', N'Transmettre au responsable de la relation client', 1,    'N', 'C', NULL, 'RRC',       'N'),
        (20, 1,    'S', 'E', NULL,     N'Attribuer au Directeur concerné',                  2,    'N', 'C', NULL, 'DIRECTEUR', 'N'),
        (30, 2,    'S', 'E', NULL,     N'Confier à un agent',                               4,    'N', 'C', NULL, 'AGENT',     'N'),
        (40, 4,    'S', 'E', NULL,     N'Soumettre le résultat au Directeur',               NULL, 'N', 'A', NULL, NULL,        'N'),
        (50, 4,    'V', 'A', NULL,     N'Valider et transmettre au Risque et Conformité',   5,    'N', 'C', NULL, 'RISQUE',    'N'),
        (60, 4,    'R', 'A', NULL,     N'Rejeter et renvoyer à l''agent',                   4,    'N', 'P', 4,    NULL,        'O'),
        (70, 5,    'V', 'E', NULL,     N'Valider et transmettre au responsable de la relation client', 6, 'N', 'P', 1, NULL,   'N'),
        (80, 5,    'R', 'E', NULL,     N'Rejeter et renvoyer au Directeur',                 2,    'N', 'P', 2,    NULL,        'O'),
        (90, 6,    'V', 'E', NULL,     N'Valider et clôturer la requête',                   NULL, 'O', 'A', NULL, NULL,        'N');
END
GO

-- 04/12/2026 : avis de recevabilite exige par une transition (colonne CT_RECEVABLE ; le schema d'origine l'exige pour « Attribuer au Directeur concerne »)
IF COL_LENGTH('dbo.REQCIRCUITTRANSITION', 'CT_RECEVABLE') IS NULL
BEGIN
    ALTER TABLE dbo.REQCIRCUITTRANSITION ADD CT_RECEVABLE char(1) NOT NULL CONSTRAINT DF_REQCIRCUITTRANSITION_RECEV DEFAULT ('N');
    EXEC('UPDATE dbo.REQCIRCUITTRANSITION SET CT_RECEVABLE = ''O'' WHERE CT_SOURCE = 1 AND CT_ACTION = ''S'' AND CT_ACTEUR = ''E'' AND CT_CIBLE = 2');
END
GO

-- 04/12/2026 : « Recevoir le resultat » : requetes cloturees dont le resultat reste a communiquer au Charge qui les avait enregistrees
IF OBJECT_ID(N'dbo.REQCIRCUITRESULTAT', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.REQCIRCUITRESULTAT (
        RQ_CODEREQUETE           decimal(35,0) NOT NULL,
        CU_CODECOMPTEUTULISATEUR decimal(35,0) NOT NULL,
        RR_DATE                  datetime      NOT NULL CONSTRAINT DF_REQCIRCUITRESULTAT_DATE DEFAULT (GETDATE()),
        RR_LU                    char(1)       NOT NULL CONSTRAINT DF_REQCIRCUITRESULTAT_LU DEFAULT ('N'),
        RR_DATELECTURE           datetime      NULL,
        CONSTRAINT PK_REQCIRCUITRESULTAT PRIMARY KEY (RQ_CODEREQUETE)
    );
END
GO
