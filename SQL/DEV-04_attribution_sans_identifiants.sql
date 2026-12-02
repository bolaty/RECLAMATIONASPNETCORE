-- =============================================
-- Author:		jijo
-- ALTER date: 02/12/2026
-- Description:	DEV-04 : plus de login ni de mot de passe dans la notification d'attribution d'etape (gabarit 0003) ;
--              liens des notifications parametres dans PARAMETRE (URLPO = lien operateurs, URLPC = lien clients, ecran Parametres)
-- =============================================
--02/12/2026 jijo
IF NOT EXISTS (SELECT 1 FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'URLPO' AND SO_CODESOCIETE = '0001')
    INSERT INTO dbo.PARAMETRE (PP_CODEPARAMETRE, SO_CODESOCIETE, PP_LIBELLE, PP_BORNEMIN, PP_BORNEMAX, PP_MONTANTMINI, PP_MONTANTMAXI, PP_TAUX, PP_MONTANT, PP_VALEUR, PL_CODENUMCOMPTE, PP_AFFICHER)
    VALUES ('URLPO', '0001', 'LIEN ENVOYE AUX OPERATEURS DANS LES NOTIFICATIONS', 0, 0, 0, 0, 0, 0, 'https://reclamationclient1.mgdigitalplus.com:1020/', 0, 'N');

IF NOT EXISTS (SELECT 1 FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'URLPC' AND SO_CODESOCIETE = '0001')
    INSERT INTO dbo.PARAMETRE (PP_CODEPARAMETRE, SO_CODESOCIETE, PP_LIBELLE, PP_BORNEMIN, PP_BORNEMAX, PP_MONTANTMINI, PP_MONTANTMAXI, PP_TAUX, PP_MONTANT, PP_VALEUR, PL_CODENUMCOMPTE, PP_AFFICHER)
    VALUES ('URLPC', '0001', 'LIEN ENVOYE AUX CLIENTS DANS LES NOTIFICATIONS', 0, 0, 0, 0, 0, 0, 'https://reclamationclient2.mgdigitalplus.com:1021/', 0, 'N');
--02/12/2026 jijo
GO

ALTER FUNCTION [dbo].[FC_APISMS]
(	
	@AG_CODEAGENCE VARCHAR(25)--//--L'agence  ce champ est obligatoire
	,@LG_CODELANGUE varchar(1000)--//--la langue  ce champ est obligatoire : c'est la langue utilisé par défaut sa valeur est 'fr'
	,@SO_RAISONSOCIAL AS varchar(1000)--//--Le nom de la société  ce champ est obligatoire
	,@LO_LOGICIEL varchar(150)	--//--ce champ est obligatoire c'est le code du logiciel appellant
	,@CU_CODECOMPTEUTULISATEUR AS varchar (50)--//--ce champ devient obligatoire quant le sms concerne la création d'un client d'un client normal
	,@SL_MESSAGECLIENT varchar(7000)--//ce champ doit être renseigné pour les messages
	,@TE_CODESMSTYPEOPERATION varchar(4)--//--Type opération sms ce champ est obligatoire	
	,@SL_LIBELLE2 varchar(1000)--//--(optionnel) ce champ est mis pour les besoins futures
	,@SM_DATEPIECE datetime--//--la date de la journée ce champ est obligatoire
	,@CODECRYPTAGE AS VARCHAR(50)--//--ce champ est obligatoire	
)
RETURNS @APISMS TABLE 
(
	SL_MESSAGECLIENT varchar(7000)
)
AS
BEGIN 
--02/12/2026 jijo
	DECLARE @URLPORTAILOPERATEUR VARCHAR(500)='', @URLPORTAILCLIENT VARCHAR(500)=''
	SELECT @URLPORTAILOPERATEUR=ISNULL(PP_VALEUR,'') FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE='URLPO' AND SO_CODESOCIETE='0001'
	SELECT @URLPORTAILCLIENT=ISNULL(PP_VALEUR,'') FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE='URLPC' AND SO_CODESOCIETE='0001'
--02/12/2026 jijo

	DECLARE @CL_LOGIN varchar(1000),@CL_MOTDEPASSE varchar(1000),@ExpressionToFind VARCHAR(50)= '#',@SENSOPERATION VARCHAR(150)= ''
	,@HEURE VARCHAR(50)= '',@NUMEROCOMPTE VARCHAR(50)= '',@MONTANTOPERATION VARCHAR(50)= '',@DATEOPERATION VARCHAR(50)= '',
	@REFERENCEPIECE VARCHAR(50)= '',@SOLDECOMPTE VARCHAR(50)= '',@PV_RAISONSOCIAL VARCHAR(50)= '',@AG_RAISONSOCIALABREGEPOURSMS VARCHAR(150)= '',
	@PP_MONTANT money=0,@AG_RAISONSOCIALENCOURS VARCHAR(150),@PD_CODETYPEPRODUIT VARCHAR(150),@DATEECHANCE VARCHAR(50)= '',@CT_CODECARTE VARCHAR(50)= '',@LIBELLETYPEREMBOURSEMENT VARCHAR(150)= '',@TYPEREMBOURSEMENT VARCHAR(150)= ''--//--20/07/2022	
	,@PERIODE VARCHAR(150)= ''--//--21/07/2022	
	,@SOLDECOMPTECREDIT VARCHAR(50)= ''--//--20/07/2022	
	
	,@EMPLOYEUR VARCHAR(1)='N'--//--14/11/2022
	,@SENSOPERATIONEMPLOYER VARCHAR(150)='Alerte débit'--//--14/11/2022
	,@RQ_CODEREQUETE VARCHAR(150)=''--//--14/11/2022
	,@CU_LOGIN VARCHAR(150)=''--//--23/02/2024
	,@CU_MOTDEPASSE VARCHAR(150)=''--//--23/02/2024
	,@AT_INDEXETAPE VARCHAR(150)=''--//--23/02/2024
	,@AT_DESCRIPTION  VARCHAR(1000)=''--//--23/02/2024
	,@AT_DATEDEBUTTRAITEMENTETAPE  VARCHAR(1000)=''--//--11/04/2024
	,@AT_DATEFINTRAITEMENTETAPE  VARCHAR(1000)=''--//--11/04/2024
	,@CU_CODECOMPTEUTULISATEURAGENTENCHARGE  VARCHAR(1000)
	,@CU_NOMUTILISATEUR varchar(1000),--13/08/2024
	@CU_CONTACT varchar(1000),--13/08/2024
	@CU_EMAIL varchar(1000)	 	--13/08/2024
    --recuperation de la derniere ligne de requete
    --SET @RQ_CODEREQUETE = (SELECT MAX(RQ_CODEREQUETE) AS RQ_CODEREQUETE FROM dbo.FT_REQREQUETE(@CODECRYPTAGE))
    SET @RQ_CODEREQUETE = (SELECT MAX(RQ_CODEREQUETE) AS RQ_CODEREQUETE FROM dbo.REQREQUETE)
	
    --recuperation des informations sur l'utilisateur
    SELECT  @CU_LOGIN =CU_LOGIN,@CU_MOTDEPASSE =CU_MOTDEPASSE FROM dbo.FT_REQCOMPTEUTILISATEUR(@CODECRYPTAGE) where CU_CODECOMPTEUTULISATEUR=@CU_CODECOMPTEUTULISATEUR
    
   
    
 	 --1-SMS CREATION DE COMPTE OPERATEUR
	IF  @TE_CODESMSTYPEOPERATION='0001'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Votre compte a été créé avec succès. Voici vos informations de connexion: ' + 'login : ' + @CU_LOGIN + '; mot de passe : ' + @CU_MOTDEPASSE + '. Accédez à la plateform via le lien ' + @URLPORTAILOPERATEUR + '' --02/12/2026 jijo

    END   
    
    
    --2-SMS CREATION DE REQUETE CLIENT
	IF  @TE_CODESMSTYPEOPERATION='0002'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Votre requête est prise en compte et est enregistrée sous le numéro de ticket '+@RQ_CODEREQUETE+'. Son statut est disponible via le lien ' + @URLPORTAILCLIENT + '. Login : ' + @CU_LOGIN + '; mot de passe : ' + @CU_MOTDEPASSE --02/12/2026 jijo
    END   
    
    --3-SMS AFFECTATION  DE REQUETE A UN AGENT
	IF  @TE_CODESMSTYPEOPERATION='0003'
	BEGIN
		 --recuperation de la derniere ligne de requete etape
		--SET @AT_INDEXETAPE = (SELECT MAX(AT_INDEXETAPE) AS AT_INDEXETAPE  FROM dbo.FT_REQREQUETEETAPE(@CODECRYPTAGE))
		SET @AT_INDEXETAPE = (SELECT MAX(AT_INDEXETAPE) AS AT_INDEXETAPE FROM  dbo.REQREQUETEETAPE) --04/04/2024
	    
		--recuperation de la description
		SELECT @AT_DESCRIPTION = AT_DESCRIPTION, @RQ_CODEREQUETE = RQ_CODEREQUETE, @AT_DATEDEBUTTRAITEMENTETAPE=CONVERT(varchar(10), AT_DATEDEBUTTRAITEMENTETAPE, 103), @AT_DATEFINTRAITEMENTETAPE=CONVERT(varchar(10), AT_DATEFINTRAITEMENTETAPE, 103) FROM dbo.FT_REQREQUETEETAPE(@CODECRYPTAGE) where AT_INDEXETAPE=@AT_INDEXETAPE                
	                                  
	    SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Vous avez une nouvelle requête à traiter. Numéro requête : ' + @RQ_CODEREQUETE + '; Description : '+ @AT_DESCRIPTION +'. Durée de traitement : Du '+@AT_DATEDEBUTTRAITEMENTETAPE+' au '+@AT_DATEFINTRAITEMENTETAPE+'. Consultez-la via le lien ' + @URLPORTAILOPERATEUR + '.' --11/04/2024 --02/12/2026 jijo
			
    END    
     
    --4-SMS CLOTURE  DE REQUETE
	IF  @TE_CODESMSTYPEOPERATION='0004'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Votre requête enregistrée sous le ticket numéro '+@RQ_CODEREQUETE+', est traitée. Nous vous prions de vous connecter sur le lien ' + @URLPORTAILCLIENT + ' pour donner votre avis sur le traitement. Login : ' + @CU_LOGIN + '; mot de passe : ' + @CU_MOTDEPASSE --02/12/2026 jijo
    END  
    
    --4-RAPPEL STATUT REQUETE CLIENT
	IF  @TE_CODESMSTYPEOPERATION='0005'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Votre requête enregistrée sous le ticket numéro '+@RQ_CODEREQUETE+', est traitée. Nous vous prions de vous connecter sur le lien ' + @URLPORTAILCLIENT + ' pour donner votre avis sur le traitement. Login : ' + @CU_LOGIN + '; mot de passe : ' + @CU_MOTDEPASSE --02/12/2026 jijo
    END  
   
    
   --4-ANNULATION CLOTURE DEFINITIVE DE LA RECLAMATION
	IF  @TE_CODESMSTYPEOPERATION='0006'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Votre requête enregistrée sous le ticket numéro '+@SL_LIBELLE2+', est réouverte par nos services. Nous vous prions de vous connecter sur le lien ' + @URLPORTAILCLIENT + ' pour donner votre avis sur le traitement. Login : ' + @CU_LOGIN + '; mot de passe : ' + @CU_MOTDEPASSE --11/04/2024 --02/12/2026 jijo
    END 
    
    --4-RELANCE DES RECLAMATION
	IF  @TE_CODESMSTYPEOPERATION='0007'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Votre requête est prise en compte et est enregistrée sous le numéro de ticket '+@RQ_CODEREQUETE+'. Son statut est disponible via le lien ' + @URLPORTAILCLIENT + '. Login : ' + @CU_LOGIN + '; mot de passe : ' + @CU_MOTDEPASSE --02/12/2026 jijo
    END 
    
    
    --8-TRANSMISSION TRIBUNAL 03/04/2024
	IF  @TE_CODESMSTYPEOPERATION='0008'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Votre requête enregistrée sous le numéro de ticket '+@SL_LIBELLE2+' a été transmise au tribunal'
    END 
    
    --9-CLOTURE PROCEDURE JUDICIAIRE 03/04/2024
	IF  @TE_CODESMSTYPEOPERATION='0009'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Cloture de la procédure judiciaire lié à votre requête enregistrée sous le numéro de ticket '+@SL_LIBELLE2+'.'
    END 
    
    --3-CLOTURE DE L ETAPE D UN REQUETE A UN ADMIN
	IF  @TE_CODESMSTYPEOPERATION='0010'
	BEGIN
		 --recuperation de la derniere ligne de requete etape
		--SET @AT_INDEXETAPE = (SELECT MAX(AT_INDEXETAPE) AS AT_INDEXETAPE  FROM dbo.FT_REQREQUETEETAPE(@CODECRYPTAGE))
		SET @AT_INDEXETAPE = (SELECT MAX(AT_INDEXETAPE) AS AT_INDEXETAPE FROM  dbo.REQREQUETEETAPE) --04/04/2024
	    
		--recuperation de la description
		SELECT @AT_DESCRIPTION = AT_DESCRIPTION, @RQ_CODEREQUETE = RQ_CODEREQUETE, @AT_DATEDEBUTTRAITEMENTETAPE=CONVERT(varchar(10), AT_DATEDEBUTTRAITEMENTETAPE, 103), @AT_DATEFINTRAITEMENTETAPE=CONVERT(varchar(10), AT_DATEFINTRAITEMENTETAPE, 103) FROM dbo.FT_REQREQUETEETAPE(@CODECRYPTAGE) where AT_INDEXETAPE=@AT_INDEXETAPE                
	    
	    --recuperation du code de l'agent en charge 
	    SELECT @CU_CODECOMPTEUTULISATEURAGENTENCHARGE=CU_CODECOMPTEUTULISATEURAGENTENCHARGE FROM  dbo.REQREQUETEETAPE where AT_INDEXETAPE=@AT_INDEXETAPE

        --recuperation des informations sur l'agent en charge 
        SELECT @CU_NOMUTILISATEUR=CAST(DECRYPTBYPASSPHRASE(@CODECRYPTAGE,CU_NOMUTILISATEUR) AS varchar(1000)),
				@CU_CONTACT=CAST(DECRYPTBYPASSPHRASE(@CODECRYPTAGE,CU_CONTACT) AS varchar(1000)),
				@CU_EMAIL=CAST(DECRYPTBYPASSPHRASE(@CODECRYPTAGE,CU_EMAIL) AS varchar(1000)) FROM  dbo.VUE_REQREQUETEETAPE where CU_CODECOMPTEUTULISATEURAGENTENCHARGE=@CU_CODECOMPTEUTULISATEURAGENTENCHARGE and AT_INDEXETAPE=@AT_INDEXETAPE
	    
	                                  
	    SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Vous avez une nouvelle etape de cette requête traiter. Numéro requête : ' + @RQ_CODEREQUETE + '; Description : '+ @AT_DESCRIPTION +'. Durée de traitement : Du '+@AT_DATEDEBUTTRAITEMENTETAPE+' au '+@AT_DATEFINTRAITEMENTETAPE+'  Traitée par '+ @CU_NOMUTILISATEUR + ' - ' +@CU_CONTACT+ ' - ' +@CU_EMAIL+ '. Consultez-la via le lien ' + @URLPORTAILOPERATEUR + '.' --02/12/2026 jijo
			
    END    
  
    --2-SMS CREATION DE REQUETE CLIENT A UN ADMIN
	IF  @TE_CODESMSTYPEOPERATION='0011'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Une nouvelle requête est enregistrée sous le numéro de ticket '+@RQ_CODEREQUETE+'. Son statut est disponible via le lien ' + @URLPORTAILCLIENT + '.' --02/12/2026 jijo
    END
    
    --4-RELANCE DES RECLAMATION A UN ADMIN
	IF  @TE_CODESMSTYPEOPERATION='0012'
	BEGIN
			SET @SL_MESSAGECLIENT= 'De la ' +@SO_RAISONSOCIAL+ '. Une nouvelle relance est enregistrée sous le numéro de ticket '+@RQ_CODEREQUETE+'. Son statut est disponible via le lien ' + @URLPORTAILCLIENT + '. ' --02/12/2026 jijo
    END 
	
	INSERT INTO @APISMS (SL_MESSAGECLIENT) VALUES (@SL_MESSAGECLIENT)
		
	 	                      
	RETURN
END
GO

ALTER PROCEDURE dbo.PS_REQREINITMDP_PARAM
    @TYPEOPERATION int,                  -- 0 = lire, 1 = enregistrer
    @CU_APPELANT   decimal(35,0),        -- compte qui appelle (doit etre ADMIN LOCAL 0002 ou ADMIN RESEAU 0003)
    @DUREE         int,
    @COMPLEXITE    varchar(1),
    @URLFRONT      varchar(500), --02/12/2026 jijo
--02/12/2026 jijo
    @URLOPERATEUR  varchar(500),         -- lien envoye aux operateurs dans les notifications
    @URLCLIENT     varchar(500)          -- lien envoye aux clients dans les notifications
--02/12/2026 jijo
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.REQCOMPTEUTILISATEUR
                   WHERE CU_CODECOMPTEUTULISATEUR = @CU_APPELANT AND TU_CODETYPEUTILISATEUR = '0001'
                     AND NA_CODETYPEUTILISATEUR IN ('0002', '0003') AND ISNULL(CU_ACTIF, '') <> 'N')
    BEGIN
        SELECT 'FALSE' AS SL_RESULTAT, 'GNE0286' AS SL_CODEMESSAGE, 'Acces refuse : reserve aux administrateurs.' AS SL_MESSAGE,
               0 AS MDP_DUREE, 'N' AS MDP_COMPLEXE, '' AS MDP_URLFRONT, '' AS LIEN_OPERATEUR, '' AS LIEN_CLIENT; --02/12/2026 jijo
        RETURN;
    END

    IF @TYPEOPERATION = 1
    BEGIN
        IF @DUREE IS NULL OR @DUREE < 5 OR @DUREE > 1440
        BEGIN
            SELECT 'FALSE' AS SL_RESULTAT, 'GNE0287' AS SL_CODEMESSAGE, 'La duree doit etre comprise entre 5 et 1440 minutes.' AS SL_MESSAGE,
                   0 AS MDP_DUREE, 'N' AS MDP_COMPLEXE, '' AS MDP_URLFRONT, '' AS LIEN_OPERATEUR, '' AS LIEN_CLIENT; --02/12/2026 jijo
            RETURN;
        END
        IF @COMPLEXITE NOT IN ('O', 'N')
        BEGIN
            SELECT 'FALSE' AS SL_RESULTAT, 'GNE0287' AS SL_CODEMESSAGE, 'Valeur de complexite invalide.' AS SL_MESSAGE,
                   0 AS MDP_DUREE, 'N' AS MDP_COMPLEXE, '' AS MDP_URLFRONT, '' AS LIEN_OPERATEUR, '' AS LIEN_CLIENT; --02/12/2026 jijo
            RETURN;
        END
--02/12/2026 jijo
        IF ISNULL(@URLOPERATEUR, '') = '' OR ISNULL(@URLCLIENT, '') = ''
        BEGIN
            SELECT 'FALSE' AS SL_RESULTAT, 'GNE0287' AS SL_CODEMESSAGE, 'Le lien operateurs et le lien clients sont obligatoires.' AS SL_MESSAGE,
                   0 AS MDP_DUREE, 'N' AS MDP_COMPLEXE, '' AS MDP_URLFRONT, '' AS LIEN_OPERATEUR, '' AS LIEN_CLIENT;
            RETURN;
        END
--02/12/2026 jijo

        UPDATE dbo.PARAMETRE SET PP_VALEUR = CAST(@DUREE AS varchar(10)) WHERE PP_CODEPARAMETRE = 'MDPDU' AND SO_CODESOCIETE = '0001';
        UPDATE dbo.PARAMETRE SET PP_VALEUR = @COMPLEXITE                 WHERE PP_CODEPARAMETRE = 'MDPCX' AND SO_CODESOCIETE = '0001';
        UPDATE dbo.PARAMETRE SET PP_VALEUR = ISNULL(@URLFRONT, '')       WHERE PP_CODEPARAMETRE = 'MDPUF' AND SO_CODESOCIETE = '0001';
--02/12/2026 jijo
        UPDATE dbo.PARAMETRE SET PP_VALEUR = @URLOPERATEUR               WHERE PP_CODEPARAMETRE = 'URLPO' AND SO_CODESOCIETE = '0001';
        UPDATE dbo.PARAMETRE SET PP_VALEUR = @URLCLIENT                  WHERE PP_CODEPARAMETRE = 'URLPC' AND SO_CODESOCIETE = '0001';
--02/12/2026 jijo
    END

    SELECT 'TRUE' AS SL_RESULTAT, 'SUCCESS' AS SL_CODEMESSAGE,
           CASE WHEN @TYPEOPERATION = 1 THEN 'Parametres enregistres.' ELSE 'OK' END AS SL_MESSAGE,
           ISNULL((SELECT TRY_CAST(PP_VALEUR AS int) FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'MDPDU' AND SO_CODESOCIETE = '0001'), 30) AS MDP_DUREE,
           CASE WHEN (SELECT PP_VALEUR FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'MDPCX' AND SO_CODESOCIETE = '0001') = 'O' THEN 'O' ELSE 'N' END AS MDP_COMPLEXE,
           ISNULL((SELECT PP_VALEUR FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'MDPUF' AND SO_CODESOCIETE = '0001'), '') AS MDP_URLFRONT, --02/12/2026 jijo
--02/12/2026 jijo
           ISNULL((SELECT PP_VALEUR FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'URLPO' AND SO_CODESOCIETE = '0001'), '') AS LIEN_OPERATEUR,
           ISNULL((SELECT PP_VALEUR FROM dbo.PARAMETRE WHERE PP_CODEPARAMETRE = 'URLPC' AND SO_CODESOCIETE = '0001'), '') AS LIEN_CLIENT;
--02/12/2026 jijo
END
GO
