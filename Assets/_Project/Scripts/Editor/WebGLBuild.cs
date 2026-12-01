using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HoldShift.Editor
{
    public static class WebGLBuild
    {
        public static void SetupAndBuild()
        {
            ProjectSetup.Setup();
            Build();
        }

        public static void Build()
        {
            const string outputPath = "Builds/WebGL";
            Directory.CreateDirectory(outputPath);

            PlayerSettings.productName = "HOLD SHIFT";
            PlayerSettings.WebGL.template = "PROJECT:HoldShift";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;

            BuildPlayerOptions options = new()
            {
                scenes = new[] { ProjectSetup.MainScenePath },
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"WebGL build failed: {report.summary.result}");
            }

            Debug.Log($"HoldShift WebGL build completed: {Path.GetFullPath(outputPath)}");
        }
    }
}
