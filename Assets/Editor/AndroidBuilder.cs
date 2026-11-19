using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AndroidBuilder
{
    [MenuItem("Juego/📱 Construir APK para Móvil y Tablet (1 Clic)")]
    public static void ConstruirAPKParaAndroid()
    {
        AssetDatabase.Refresh();

        string downloadsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        string apkPath = Path.Combine(downloadsDir, "MomiasDeGuanajuato.apk");

        RestaurarSDKUnityHub();

        // 1. Configurar ajustes de Android automáticos y Nombre del Juego
        PlayerSettings.productName = "Momias de Guanajuato";
        PlayerSettings.companyName = "Paola y Jenni";

        // Configuración del Logo / Ícono de la App
        string sourceLogoPath = @"C:\Users\ADMIN\.gemini\antigravity\brain\872a3237-d38b-4734-9e83-abeca50664a8\.user_uploaded\media_1795064274234_2d01d636.jpg";
        string targetLogoAsset = "Assets/AppIcon_Momias.jpg";
        if (File.Exists(sourceLogoPath))
        {
            try
            {
                if (!File.Exists(targetLogoAsset))
                {
                    File.Copy(sourceLogoPath, targetLogoAsset, true);
                    AssetDatabase.ImportAsset(targetLogoAsset, ImportAssetOptions.ForceUpdate);
                }

                TextureImporter importer = AssetImporter.GetAtPath(targetLogoAsset) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                }

                Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(targetLogoAsset);
                if (iconTex != null)
                {
                    PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new Texture2D[] { iconTex });
                    PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new Texture2D[] { iconTex });
                    Debug.Log("<color=green>[AndroidBuilder] ¡Ícono personalizado 'Momias de Guanajuato' configurado con éxito!</color>");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AndroidBuilder] No se pudo asignar ícono automático: " + ex.Message);
            }
        }

        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.PaolaYJenni.MomiasDeGuanajuato");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

        // 2. Escenas en orden exacto
        List<string> sceneList = new List<string>
        {
            "Assets/Scenes/MenuPrincipal.unity",
            "Assets/Scenes/Nivel1.unity",
            "Assets/Scenes/Nivel 2.unity"
        };

        if (File.Exists("Assets/Scenes/Nivel 3.unity"))
        {
            sceneList.Add("Assets/Scenes/Nivel 3.unity");
        }

        if (File.Exists("Assets/Scenes/Nivel 4.unity"))
        {
            sceneList.Add("Assets/Scenes/Nivel 4.unity");
        }

        string[] scenes = sceneList.ToArray();

        foreach (string scene in scenes)
        {
            if (!File.Exists(scene))
            {
                Debug.LogError($"[AndroidBuilder] No se encontró la escena: {scene}");
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("Error de Escenas", $"No se encontró la escena: {scene}", "Aceptar");
                }
                return;
            }
        }

        if (File.Exists(apkPath))
        {
            try { File.Delete(apkPath); } catch { }
        }

        Debug.Log($"<color=cyan>[AndroidBuilder] Iniciando compilación de APK ({scenes.Length} escenas)...</color>");

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = apkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"<color=green>[AndroidBuilder] ¡APK generado con éxito! Tamaño: {summary.totalSize / 1024 / 1024} MB. Guardado en: {apkPath}</color>");

            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("¡APK Listo!",
                    $"El juego se ha compilado y empaquetado correctamente como APK en:\n\n{apkPath}\n\nListo para instalar y jugar en Celular y Tablet.", "Abrir Carpeta");
                EditorUtility.RevealInFinder(apkPath);
            }
        }
        else
        {
            string errorMsg = $"Error al compilar APK: {summary.result}.";
            foreach (var step in report.steps)
            {
                foreach (var msg in step.messages)
                {
                    if (msg.type == LogType.Error || msg.type == LogType.Exception)
                    {
                        errorMsg += $"\n• {msg.content}";
                    }
                }
            }

            Debug.LogError($"<color=red>[AndroidBuilder] {errorMsg}</color>");
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Error en Build APK", errorMsg, "Aceptar");
            }
        }
    }

    [MenuItem("Juego/🚀 Descargar e Instalar Android SDK Automático (Fix Total)")]
    public static void DescargarEInstalarSDK()
    {
        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string userSdk = Path.Combine(userProfile, "UnityAndroidSDK");
        Directory.CreateDirectory(userSdk);

        string defaultUnitySdk = @"C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK";

        // 1. Copiar herramientas existentes de Unity Hub
        if (Directory.Exists(defaultUnitySdk))
        {
            EditorUtility.DisplayProgressBar("Configurando SDK Android", "Copiando herramientas base de Unity Hub...", 0.1f);
            CopiarDirectorio(defaultUnitySdk, userSdk);
        }

        string tempDir = Path.Combine(Path.GetTempPath(), "AndroidSdkDownloads");
        Directory.CreateDirectory(tempDir);

        try
        {
            using (var client = new System.Net.WebClient())
            {
                // 2. Descargar e instalar Platform Tools 36
                string platformToolsDir = Path.Combine(userSdk, "platform-tools");
                if (!Directory.Exists(platformToolsDir) || !File.Exists(Path.Combine(platformToolsDir, "source.properties")))
                {
                    EditorUtility.DisplayProgressBar("Descargando SDK Android", "Descargando Platform-Tools (12 MB)...", 0.3f);
                    string ptZip = Path.Combine(tempDir, "platform-tools.zip");
                    if (!File.Exists(ptZip) || new FileInfo(ptZip).Length < 1000000)
                    {
                        client.DownloadFile("https://dl.google.com/android/repository/platform-tools_r36.0.0-windows.zip", ptZip);
                    }

                    EditorUtility.DisplayProgressBar("Instalando SDK Android", "Extrayendo Platform-Tools...", 0.5f);
                    DescomprimirConTar(ptZip, userSdk);
                }

                // 3. Descargar e instalar Platform 34 (Android 14)
                string platformsDir = Path.Combine(userSdk, "platforms");
                Directory.CreateDirectory(platformsDir);
                string targetP34 = Path.Combine(platformsDir, "android-34");

                if (!Directory.Exists(targetP34) || !File.Exists(Path.Combine(targetP34, "android.jar")))
                {
                    EditorUtility.DisplayProgressBar("Descargando SDK Android", "Descargando Android Platform 34 (55 MB)...", 0.6f);
                    string p34Zip = Path.Combine(tempDir, "platform-34.zip");
                    if (!File.Exists(p34Zip) || new FileInfo(p34Zip).Length < 1000000)
                    {
                        client.DownloadFile("https://dl.google.com/android/repository/platform-34_r02.zip", p34Zip);
                    }

                    EditorUtility.DisplayProgressBar("Instalando SDK Android", "Extrayendo Android Platform 34...", 0.8f);
                    string extractP34Dir = Path.Combine(tempDir, "p34_extract");
                    Directory.CreateDirectory(extractP34Dir);
                    DescomprimirConTar(p34Zip, extractP34Dir);

                    // Buscar carpeta extraída
                    string[] subdirs = Directory.GetDirectories(extractP34Dir);
                    if (subdirs.Length > 0)
                    {
                        if (Directory.Exists(targetP34)) { try { Directory.Delete(targetP34, true); } catch { } }
                        CopiarDirectorio(subdirs[0], targetP34);
                    }
                }
            }

            // 4. Asignar ruta activa en Unity
            EditorPrefs.SetBool("AndroidSdkRootUseEmbedded", false);
            EditorPrefs.SetString("AndroidSdkRoot", userSdk);

            EditorUtility.ClearProgressBar();
            Debug.Log($"<color=green>[AndroidBuilder] ¡SDK Android 34 y Platform-Tools 36 instalados y configurados al 100% en: {userSdk}!</color>");
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("¡SDK Instalado con Éxito!",
                    $"El Android SDK ha quedado instalado y configurado correctamente en:\n\n{userSdk}\n\nCon Platform Tools 36 y Android Platform 34.\nYa puedes compilar el APK sin ningún error.", "Entendido");
            }
        }
        catch (Exception ex)
        {
            EditorUtility.ClearProgressBar();
            Debug.LogError("[AndroidBuilder] Error instalando SDK: " + ex.Message);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Error al descargar SDK", ex.Message, "Aceptar");
            }
        }
    }

    private static void DescomprimirConTar(string zipFile, string destino)
    {
        try
        {
            var p = new System.Diagnostics.Process();
            p.StartInfo.FileName = "tar.exe";
            p.StartInfo.Arguments = $"-xf \"{zipFile}\" -C \"{destino}\"";
            p.StartInfo.CreateNoWindow = true;
            p.StartInfo.UseShellExecute = false;
            p.Start();
            p.WaitForExit(30000);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[AndroidBuilder] Error usando tar.exe: " + ex.Message);
        }
    }

    [MenuItem("Juego/⚡ Abrir e Instalar SDK (Ventana Visible)")]
    public static void EjecutarInstaladorBat()
    {
        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string bat = Path.Combine(userProfile, "Downloads", "Instalar_SDK_Android.bat");
        if (File.Exists(bat))
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = bat,
                UseShellExecute = true
            });
        }
        else
        {
            EditorUtility.DisplayDialog("Instalador no encontrado", $"No se encontró el archivo en:\n{bat}", "Aceptar");
        }
    }

    private static void RestaurarSDKUnityHub()
    {
        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string userSdk = Path.Combine(userProfile, "UnityAndroidSDK");
        string p34 = Path.Combine(userSdk, @"platforms\android-34");

        if (Directory.Exists(userSdk) && Directory.Exists(p34) && File.Exists(Path.Combine(p34, "android.jar")))
        {
            EditorPrefs.SetBool("AndroidSdkRootUseEmbedded", false);
            EditorPrefs.SetString("AndroidSdkRoot", userSdk);
            return;
        }

        string bat = Path.Combine(userProfile, "Downloads", "Instalar_SDK_Android.bat");
        if (File.Exists(bat))
        {
            try
            {
                var proc = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = bat,
                    UseShellExecute = true
                });
                if (proc != null)
                {
                    proc.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AndroidBuilder] Error al ejecutar instalador BAT: " + ex.Message);
            }
        }

        if (Directory.Exists(userSdk) && Directory.Exists(p34) && File.Exists(Path.Combine(p34, "android.jar")))
        {
            EditorPrefs.SetBool("AndroidSdkRootUseEmbedded", false);
            EditorPrefs.SetString("AndroidSdkRoot", userSdk);
            return;
        }

        // Si no se ejecutó, intentar descarga interna
        DescargarEInstalarSDK();
    }

    private static void CopiarDirectorio(string origen, string destino)
    {
        Directory.CreateDirectory(destino);
        foreach (string file in Directory.GetFiles(origen))
        {
            string destFile = Path.Combine(destino, Path.GetFileName(file));
            if (!File.Exists(destFile))
            {
                try { File.Copy(file, destFile, true); } catch { }
            }
        }
        foreach (string dir in Directory.GetDirectories(origen))
        {
            string destSubDir = Path.Combine(destino, Path.GetFileName(dir));
            CopiarDirectorio(dir, destSubDir);
        }
    }

    [MenuItem("Juego/🔍 Comprobar qué SDKs están instalados")]
    public static void ComprobarSDKs()
    {
        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string androidStudioSdk = Path.Combine(userProfile, @"AppData\Local\Android\Sdk");
        string defaultUnitySdk = @"C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK";

        string info = "DIAGNÓSTICO ANDROID SDK:\n\n";

        info += $"1. SDK de Unity Hub:\nExiste: {Directory.Exists(defaultUnitySdk)}\nRuta: {defaultUnitySdk}\n";
        if (Directory.Exists(defaultUnitySdk))
        {
            string[] subdirs = Directory.GetDirectories(defaultUnitySdk);
            info += $"Carpetas: {string.Join(", ", subdirs)}\n";
            string pUnity = Path.Combine(defaultUnitySdk, "platforms");
            if (Directory.Exists(pUnity))
            {
                string[] p = Directory.GetDirectories(pUnity);
                info += $"Plataformas Unity: {(p.Length > 0 ? string.Join(", ", p) : "¡NINGUNA!")}\n";
            }
        }

        info += $"\n2. SDK de Android Studio / AppData:\nExiste: {Directory.Exists(androidStudioSdk)}\nRuta: {androidStudioSdk}\n";
        if (Directory.Exists(androidStudioSdk))
        {
            string platforms = Path.Combine(androidStudioSdk, "platforms");
            if (Directory.Exists(platforms))
            {
                string[] p = Directory.GetDirectories(platforms);
                info += $"Plataformas: {(p.Length > 0 ? string.Join(", ", p) : "¡NINGUNA! Carpeta vacía")}\n";
            }
            else
            {
                info += "No tiene carpeta 'platforms'\n";
            }
        }

        info += $"\nEditorPrefs AndroidSdkRoot: '{EditorPrefs.GetString("AndroidSdkRoot")}'\n";
        info += $"EditorPrefs AndroidSdkRootUseEmbedded: {EditorPrefs.GetBool("AndroidSdkRootUseEmbedded", true)}\n";

        Debug.Log(info);
        EditorUtility.DisplayDialog("Diagnóstico SDK", info, "Aceptar");
    }
}
