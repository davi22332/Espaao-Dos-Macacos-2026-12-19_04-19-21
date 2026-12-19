#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MacacosNoEspaco.Menu
{
    /// Gera Assets/Prefabs/UI/MainMenu.prefab e Assets/Prefabs/Menu/MenuBackground.prefab (+ Resources/MenuPrefabRefs).
    public static class MenuPrefabBuilder
    {
        const string RefsPath = "Assets/Resources/MenuPrefabRefs.asset";

        static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        [MenuItem("Macacos/Gerar prefabs do menu")]
        public static void Build()
        {
            Folder("Assets", "Prefabs"); Folder("Assets/Prefabs", "UI"); Folder("Assets/Prefabs", "Menu"); Folder("Assets", "Resources");

            var ui = MainMenu.BuildUI(null).gameObject;
            var bg = MenuBackground.Build();
            var country = ui.transform.Find("País").gameObject; var profile = ui.transform.Find("Modo").gameObject;
            country.transform.SetParent(null, false); profile.transform.SetParent(null, false);
            country.name = "NewGameCountry"; profile.name = "NewGameProfile";

            var refs = AssetDatabase.LoadAssetAtPath<MenuPrefabRefs>(RefsPath);
            if (refs == null) { refs = ScriptableObject.CreateInstance<MenuPrefabRefs>(); AssetDatabase.CreateAsset(refs, RefsPath); }
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(RefsPath)) if (o != refs && o != null) AssetDatabase.RemoveObjectFromAsset(o);

            var seen = new HashSet<Object>();
            foreach (var o in EditorUtility.CollectDependencies(new Object[] { ui, bg, country, profile }))
            {
                if (o == null || EditorUtility.IsPersistent(o) || !seen.Add(o)) continue;
                if (!(o is Texture || o is Sprite || o is Material || o is Mesh)) continue;
                o.hideFlags = HideFlags.None;
                AssetDatabase.AddObjectToAsset(o, refs);
            }
            AssetDatabase.SaveAssets();

            refs.mainMenu = PrefabUtility.SaveAsPrefabAsset(ui, "Assets/Prefabs/UI/MainMenu.prefab");
            refs.background = PrefabUtility.SaveAsPrefabAsset(bg, "Assets/Prefabs/Menu/MenuBackground.prefab");
            refs.newGameCountry = PrefabUtility.SaveAsPrefabAsset(country, "Assets/Prefabs/UI/NewGameCountry.prefab");
            refs.newGameProfile = PrefabUtility.SaveAsPrefabAsset(profile, "Assets/Prefabs/UI/NewGameProfile.prefab");
            Object.DestroyImmediate(country); Object.DestroyImmediate(profile);
            Object.DestroyImmediate(ui); Object.DestroyImmediate(bg);
            EditorUtility.SetDirty(refs);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[Menu] Prefabs gerados: MainMenu e MenuBackground.");
        }
    }
}
#endif
