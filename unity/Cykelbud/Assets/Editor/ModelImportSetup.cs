using UnityEditor;

namespace Cykelbud.EditorTools
{
    /// <summary>Paketler altındaki modelleri oyunun okuyabileceği şekilde içe aktarır (yol yönü analizi için).</summary>
    public class ModelImportSetup : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("/Paketler/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importCameras = false;
            importer.importLights = false;
        }
    }
}
