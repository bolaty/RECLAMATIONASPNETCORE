-- =============================================
-- Author:		jijo
-- ALTER date: 03/12/2026
-- Description:	MAJ-02 : ajout de valeurs dans la liste "Mode de collecte" (table REQMODECOLLECTE, lue sans filtre par pvgReqmodecollecteCombo) :
--              Reseaux sociaux, Agence Treichville, Agence Adjame, Agence Vallon, Sur terrain.
--              Codes 04 a 08 : apres le code 03, car le mode par defaut d'un compte client est le 3e element du resultat (ordre de la cle primaire).
--              Les libelles existants (01 a 03) ne sont pas modifies (l'historique des reclamations les reference).
--              Script rejouable : chaque insertion est protegee par IF NOT EXISTS.
-- =============================================
--03/12/2026 jijo
IF NOT EXISTS (SELECT 1 FROM dbo.REQMODECOLLECTE WHERE MC_CODEMODECOLLETE = '04')
    INSERT INTO dbo.REQMODECOLLECTE (MC_CODEMODECOLLETE, MC_LIBELLEMODECOLLETE, MC_STATUT) VALUES ('04', N'R' + NCHAR(233) + N'seaux sociaux', 'O');
IF NOT EXISTS (SELECT 1 FROM dbo.REQMODECOLLECTE WHERE MC_CODEMODECOLLETE = '05')
    INSERT INTO dbo.REQMODECOLLECTE (MC_CODEMODECOLLETE, MC_LIBELLEMODECOLLETE, MC_STATUT) VALUES ('05', N'Agence Treichville', 'O');
IF NOT EXISTS (SELECT 1 FROM dbo.REQMODECOLLECTE WHERE MC_CODEMODECOLLETE = '06')
    INSERT INTO dbo.REQMODECOLLECTE (MC_CODEMODECOLLETE, MC_LIBELLEMODECOLLETE, MC_STATUT) VALUES ('06', N'Agence Adjam' + NCHAR(233), 'O');
IF NOT EXISTS (SELECT 1 FROM dbo.REQMODECOLLECTE WHERE MC_CODEMODECOLLETE = '07')
    INSERT INTO dbo.REQMODECOLLECTE (MC_CODEMODECOLLETE, MC_LIBELLEMODECOLLETE, MC_STATUT) VALUES ('07', N'Agence Vallon', 'O');
IF NOT EXISTS (SELECT 1 FROM dbo.REQMODECOLLECTE WHERE MC_CODEMODECOLLETE = '08')
    INSERT INTO dbo.REQMODECOLLECTE (MC_CODEMODECOLLETE, MC_LIBELLEMODECOLLETE, MC_STATUT) VALUES ('08', N'Sur terrain', 'O');
--03/12/2026 jijo
GO
