using UnityEditor;

namespace Game.Editor
{
    sealed class ModelImportSettings : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/Models/Props/")) return;
            if (assetImporter is ModelImporter importer) importer.isReadable = true;
        }
    }
}
