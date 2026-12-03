-- =============================================
-- Author:		jijo
-- ALTER date: 03/12/2026
-- Description:	MAJ-05 (avec DEV-11) : remise a zero des droits attribues aux comptes "Admin local" (NATUREREQTYPEUTILISATEUR 0002), seul profil concerne.
--              Depuis DEV-11, le type de compte n'accorde plus aucun droit : seuls comptent les droits coches dans la fiche du compte
--              (table REQUTILISATEURDROIT). Apres ce script, les Admin locaux n'ont plus aucun droit et le client les leur redonne
--              dans l'ecran Operateur, depuis un compte qui detient "consultation du menu operateur" et "creation d'un operateur"
--              (par exemple un Admin reseau).
--              Egalement supprime : les lignes du droit 2 (MN_RELANCE, DP_STATUT = 'N' dans le catalogue), devenues inaccessibles
--              (l'ecran Operateur ne les propose plus et le serveur ne les lit plus).
--              SECURITE
--              - @Simulation = 1 par defaut : tout est execute puis ANNULE (ROLLBACK), seuls les comptages sont affiches.
--                Mettre @Simulation = 0 pour appliquer reellement.
--              - Une sauvegarde de la table est creee avant toute suppression : REQUTILISATEURDROIT_SAV_<aaaammjj>.
--              - Garde-fou anti-verrouillage : si, apres suppression, plus aucun compte operateur actif ne detient les droits 3
--                (MN_OPERATEUR) et 7 (OP_CREATION_OPERATEUR), tout est annule et rien n'est modifie.
--              Retour arriere : DELETE FROM dbo.REQUTILISATEURDROIT; INSERT INTO dbo.REQUTILISATEURDROIT SELECT * FROM dbo.REQUTILISATEURDROIT_SAV_<aaaammjj>;
--              Variantes de perimetre (a valider avec le client, CLI-11) : tous les comptes -> retirer la jointure et le filtre NA ;
--              liste nominative -> remplacer le filtre NA par U.CU_CODECOMPTEUTULISATEUR IN (...).
-- =============================================
SET NOCOUNT ON;
--03/12/2026 jijo
DECLARE @Simulation bit = 1;   --03/12/2026 jijo  1 = simulation (ROLLBACK), 0 = application reelle
DECLARE @Erreur bit = 0;
DECLARE @Avant int, @Supprimes int, @SupprimesRelance int, @Gestionnaires int, @Comptes int;
DECLARE @Sav sysname = 'REQUTILISATEURDROIT_SAV_' + CONVERT(varchar(8), GETDATE(), 112);

BEGIN TRAN;

-- Sauvegarde (une seule par jour ; conservee seulement si le script est applique)
IF OBJECT_ID('dbo.' + @Sav) IS NULL
    EXEC ('SELECT * INTO dbo.' + @Sav + ' FROM dbo.REQUTILISATEURDROIT');

SELECT @Avant = COUNT(*) FROM dbo.REQUTILISATEURDROIT;
SELECT @Comptes = COUNT(DISTINCT D.CU_CODECOMPTEUTULISATEUR)
FROM dbo.REQUTILISATEURDROIT D JOIN dbo.REQCOMPTEUTILISATEUR U ON U.CU_CODECOMPTEUTULISATEUR = D.CU_CODECOMPTEUTULISATEUR
WHERE U.NA_CODETYPEUTILISATEUR = '0002';

--03/12/2026 jijo debut
DELETE D
FROM dbo.REQUTILISATEURDROIT D
JOIN dbo.REQCOMPTEUTILISATEUR U ON U.CU_CODECOMPTEUTULISATEUR = D.CU_CODECOMPTEUTULISATEUR
WHERE U.NA_CODETYPEUTILISATEUR = '0002';
SET @Supprimes = @@ROWCOUNT;

DELETE FROM dbo.REQUTILISATEURDROIT WHERE DP_CODEDROITCOMPTEUTULISATEUR = 2;
SET @SupprimesRelance = @@ROWCOUNT;
--03/12/2026 jijo fin

-- Garde-fou anti-verrouillage
SELECT @Gestionnaires = COUNT(*)
FROM dbo.REQCOMPTEUTILISATEUR U
WHERE U.TU_CODETYPEUTILISATEUR = '0001' AND U.CU_ACTIF = 'O'
  AND EXISTS (SELECT 1 FROM dbo.REQUTILISATEURDROIT D WHERE D.CU_CODECOMPTEUTULISATEUR = U.CU_CODECOMPTEUTULISATEUR AND D.DP_CODEDROITCOMPTEUTULISATEUR = 3)
  AND EXISTS (SELECT 1 FROM dbo.REQUTILISATEURDROIT D WHERE D.CU_CODECOMPTEUTULISATEUR = U.CU_CODECOMPTEUTULISATEUR AND D.DP_CODEDROITCOMPTEUTULISATEUR = 7);
IF @Gestionnaires = 0
BEGIN
    SET @Erreur = 1;
    PRINT 'ANNULE : plus aucun compte operateur actif ne detiendrait les droits 3 (menu operateur) et 7 (creation d''operateur). Donner d''abord ces droits a un compte non concerne (ex. Admin reseau), puis relancer.';
END

SELECT @Avant AS lignes_avant, @Comptes AS comptes_admin_local_concernes, @Supprimes AS lignes_admin_local_supprimees,
       @SupprimesRelance AS lignes_droit_2_supprimees, @Gestionnaires AS gestionnaires_restants,
       (SELECT COUNT(*) FROM dbo.REQUTILISATEURDROIT) AS lignes_apres;

IF @Erreur = 1 OR @Simulation = 1
BEGIN
    ROLLBACK;
    PRINT CASE WHEN @Erreur = 1 THEN 'Aucune modification (erreur).' ELSE 'SIMULATION terminee : rien n''a ete modifie (ROLLBACK). Mettre @Simulation = 0 pour appliquer.' END;
END
ELSE
BEGIN
    COMMIT;
    PRINT 'Applique. Sauvegarde : dbo.' + @Sav;
END
--03/12/2026 jijo
GO
