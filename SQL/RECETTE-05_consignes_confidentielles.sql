-- Correctif de recette (04/12/2026 jijo) : confidentialite des consignes.
-- 1) Parametre CONSV (O = tout le monde voit les consignes = comportement actuel, N = seuls les acteurs concernes). Defaut : O.
-- 2) Colonne CJ_CONSIGNE du journal du circuit (O = texte adresse a quelqu'un, donc masquable). Les anciennes lignes restent visibles (N).
-- Relancable sans risque. La meme definition est appliquee automatiquement par l'API (CircuitService.AssurerTables) si le script n'est pas joue.
IF NOT EXISTS (SELECT 1 FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'CONSV' AND SO_CODESOCIETE = '0001')
    INSERT INTO dbo.PARAMETRE (PP_CODEPARAMETRE, SO_CODESOCIETE, PP_LIBELLE, PP_BORNEMIN, PP_BORNEMAX, PP_MONTANTMINI, PP_MONTANTMAXI, PP_TAUX, PP_MONTANT, PP_VALEUR, PL_CODENUMCOMPTE, PP_AFFICHER)
    VALUES ('CONSV', '0001', 'CONSIGNES VISIBLES PAR TOUS (O/N) : O = TOUT LE MONDE VOIT, N = SEULS LES ACTEURS CONCERNES', 0, 0, 0, 0, 0, 0, 'O', 0, 'N');
GO
IF OBJECT_ID(N'dbo.REQCIRCUITJOURNAL', N'U') IS NOT NULL AND COL_LENGTH('dbo.REQCIRCUITJOURNAL', 'CJ_CONSIGNE') IS NULL
    ALTER TABLE dbo.REQCIRCUITJOURNAL ADD CJ_CONSIGNE char(1) NOT NULL CONSTRAINT DF_REQCIRCUITJOURNAL_CONSIGNE DEFAULT ('N');
GO