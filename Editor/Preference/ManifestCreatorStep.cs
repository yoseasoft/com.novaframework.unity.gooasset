/// -------------------------------------------------------------------------------
/// Copyright (C) 2025 - 2026, Hainan Yuanyou Information Technology Co., Ltd. Guangzhou Branch
///
/// Permission is hereby granted, free of charge, to any person obtaining a copy
/// of this software and associated documentation files (the "Software"), to deal
/// in the Software without restriction, including without limitation the rights
/// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
/// copies of the Software, and to permit persons to whom the Software is
/// furnished to do so, subject to the following conditions:
///
/// The above copyright notice and this permission notice shall be included in
/// all copies or substantial portions of the Software.
///
/// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
/// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
/// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
/// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
/// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
/// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
/// THE SOFTWARE.
/// -------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;

using UnityEditor;
using UnityEngine;

using GooAsset.Editor.Build;

namespace NovaFramework.Editor.Preference
{
    /// <summary>
    /// GooAsset资源清单配置创建器，实现模块安装接口
    /// </summary>
    public class ManifestCreatorStep : InstallationStep
    {
        // 保存ManifestConfig为Asset
        const string graphicAssetConfigPath = NovaFramework.PresetConfiguration.DefaultProjectEditorRelativePath + @"/AssetBuildConfig/GraphicManifestConfig.asset";
        const string environmentAssetConfigPath = NovaFramework.PresetConfiguration.DefaultProjectEditorRelativePath + @"/AssetBuildConfig/EnvironmentManifestConfig.asset";

        public void Install(Action onComplete, Action onError)
        {
            Logger.Info("开始创建资源清单配置");

            try
            {
                // 确保Resources目录存在
                string resourcesPath = Path.Combine(Application.dataPath, "Editor/AssetBuildConfig");
                if (!Directory.Exists(resourcesPath))
                {
                    Directory.CreateDirectory(resourcesPath);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }

                // 直接创建ManifestConfig实例
                var graphicManifestConfig = ScriptableObject.CreateInstance<ManifestConfig>();
                var environmentManifestConfig = ScriptableObject.CreateInstance<ManifestConfig>();

                // 设置构建选项
                graphicManifestConfig.buildAssetBundleOptions = BuildAssetBundleOptions.ChunkBasedCompression;
                environmentManifestConfig.buildAssetBundleOptions = BuildAssetBundleOptions.ChunkBasedCompression;

                // 从repo_manifest.xml获取配置路径
                var localPaths = Manifest.RepoManifest.Instance.localPaths;
                var aotLibraryPathObject = localPaths.Find(path => path.name == "AOT_LIBRARY_PATH");
                var linkLibraryPathObject = localPaths.Find(path => path.name == "LINK_LIBRARY_PATH");
                var contextFilePathObject = localPaths.Find(path => path.name == "CONTEXT_FILE_PATH");
                var configFilePathObject = localPaths.Find(path => path.name == "CONFIG_FILE_PATH");

                string aotLibraryPath = aotLibraryPathObject?.defaultValue ?? PresetConfiguration.DefaultOriginalResourceRelativePath + @"/Aot";
                string codeLibraryPath = linkLibraryPathObject?.defaultValue ?? PresetConfiguration.DefaultOriginalResourceRelativePath + @"/Code";
                string contextFilePath = contextFilePathObject?.defaultValue ?? PresetConfiguration.DefaultOriginalResourceRelativePath + @"/Context";
                string configFilePath = configFilePathObject?.defaultValue ?? PresetConfiguration.DefaultOriginalResourceRelativePath + @"/Config";
                string scenePath = PresetConfiguration.DefaultOriginalResourceRelativePath + @"/Scene";
                string modelPath = PresetConfiguration.DefaultOriginalResourceRelativePath + @"/Model";
                string guiPath = PresetConfiguration.DefaultOriginalResourceRelativePath + @"/Gui";
                string texturePath = PresetConfiguration.DefaultOriginalResourceRelativePath + @"/Texture";
                
                // 创建默认资源组
                UnityEngine.Object aotLibraryTarget = GetOrCreateAssetAtPath(aotLibraryPath);
                UnityEngine.Object codeLibraryTarget = GetOrCreateAssetAtPath(codeLibraryPath);
                UnityEngine.Object contextFileTarget = GetOrCreateAssetAtPath(contextFilePath);
                UnityEngine.Object configFileTarget = GetOrCreateAssetAtPath(configFilePath);
                UnityEngine.Object sceneTarget = GetOrCreateAssetAtPath(scenePath);
                UnityEngine.Object modelTarget = GetOrCreateAssetAtPath(modelPath);
                UnityEngine.Object guiTarget = GetOrCreateAssetAtPath(guiPath);
                UnityEngine.Object textureTarget = GetOrCreateAssetAtPath(texturePath);

                Group aotLibraryGroup = CreateGroup("元代码库", "t:TextAsset", "aot", BundleMode.整组打包, aotLibraryTarget, false);
                Group codeLibraryGroup = CreateGroup("链接代码库", "t:TextAsset", "code", BundleMode.单独打包, codeLibraryTarget, false);
                Group contextFileGroup = CreateGroup("环境配置", "t:TextAsset", "context", BundleMode.整组打包, contextFileTarget, false);
                Group configFileGroup = CreateGroup("数据配置", "t:TextAsset", "config", BundleMode.整组打包, configFileTarget, false);
                Group sceneGroup = CreateGroup("场景", "t:Scene", "scene", BundleMode.单独打包, sceneTarget, true);
                Group modelGroup = CreateGroup("模型", "t:Prefab", "model", BundleMode.按文件夹打包, modelTarget, true);
                // UGUI构建形式
                // Group guiGroup = CreateGroup("界面预制体", "t:Prefab", "ugui", BundleMode.按文件夹打包, guiTarget, true);
                // FGUI构建形式
                Group guiLayoutGroup = CreateGroup("界面布局", "t:TextAsset", "fgui_bytes", BundleMode.整组打包, guiTarget, false);
                Group guiTextureGroup = CreateGroup("界面图片", "t:Texture", "fgui_texture", BundleMode.单独打包, guiTarget, false);
                Group guiSoundGroup = CreateGroup("界面音效", "t:AudioClip", "fgui_audio", BundleMode.单独打包, guiTarget, false);
                Group textureGroup = CreateGroup("图片", "t:Texture", "texture", BundleMode.按文件夹打包, textureTarget, true);


                // 将默认组添加到组列表
                // manifestConfig.groups = new List<Group>() { aotLibraryGroup, codeLibraryGroup, guiGroup, textureGroup};
                graphicManifestConfig.groups = new List<Group>() {
                    sceneGroup,
                    modelGroup,
                    textureGroup,
                };

                AssetDatabase.CreateAsset(graphicManifestConfig, graphicAssetConfigPath);
                Logger.Info($"已创建资源清单配置: {graphicAssetConfigPath}");

                //AssetDatabase.SaveAssets();
                //AssetDatabase.Refresh();

                environmentManifestConfig.groups = new List<Group>() {
                    aotLibraryGroup,
                    codeLibraryGroup,
                    contextFileGroup,
                    configFileGroup,
                    guiLayoutGroup,
                    guiTextureGroup,
                    guiSoundGroup,
                };

                AssetDatabase.CreateAsset(environmentManifestConfig, environmentAssetConfigPath);
                Logger.Info($"已创建资源清单配置: {environmentAssetConfigPath}");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            catch (Exception ex)
            {
                Logger.Info($"创建资源清单配置时出错: {ex.Message}");
                Logger.Info($"创建资源清单配置时出错: {ex.Message}\n{ex.StackTrace}");
            }
            
            // 调用完成回调
            onComplete?.Invoke();
        }
        
        internal Group CreateGroup(string note, string filter, string bundleName, BundleMode bundleMode, UnityEngine.Object target, bool isDependency)
        {
            var group = new Group();
            group.note = note;
            group.bundleMode = bundleMode;
            group.buildTargetList = new BuildTarget[] {};
            group.filter = filter;
            group.target = target;
            group.assetBundleFileName = bundleName;
            group.isNeedHandleDependencies = isDependency;
            return group;
        }
        
        /// <summary>
        /// 确保路径目录存在并返回对应的Object引用
        /// </summary>
        /// <param name="path">资源路径</param>
        /// <returns>资源对象</returns>
        private UnityEngine.Object GetOrCreateAssetAtPath(string path)
        {
            // 确保目录存在
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
       
            return AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
        }

        public void Uninstall(Action onComplete, Action onError)
        {
            Logger.Info("GooAssetManifestCreator: 执行卸载操作");

            // 卸载逻辑（如果需要）
            // 例如：删除创建的资源清单配置文件
            AssetDatabase.DeleteAsset(graphicAssetConfigPath);
            AssetDatabase.DeleteAsset(environmentAssetConfigPath);
            // 调用完成回调
            onComplete?.Invoke();
        }
    }
}
