using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

internal sealed class ScrapWindowsShaderFilter : IPreprocessShaders
{
    public int callbackOrder => int.MinValue;

    public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
    {
        // SCRAP does not use Sentis at runtime. These editor-package shaders fail under DXC.
        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneWindows64 &&
            shader.name.StartsWith("Hidden/Sentis/", StringComparison.Ordinal))
            variants.Clear();
    }
}
