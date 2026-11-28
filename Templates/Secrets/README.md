# Secreto local de Google OAuth

1. Crea `Assets/ScriptableObjects/Networking/Secrets/` desde el explorador de archivos.
2. Copia `GoogleOAuthClientSecret.asset` y `GoogleOAuthClientSecret.asset.meta` desde esta carpeta. Conserva ambos nombres para que Unity importe el asset con el GUID de la plantilla.
3. En Unity, abre el asset copiado y pega en **Value** el secreto del cliente OAuth de tipo **Desktop app**. Asigna el asset al campo **Client Secret** de `GoogleAuthSettings`.

La copia local queda excluida de Git y Plastic SCM. Mantén vacío el campo **Value** de la plantilla.
