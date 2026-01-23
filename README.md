# 战争迷雾系统说明文档

## 一、概述

### 1. 系统简介

FogOfWar是Unity引擎下基于URP（Universal Render Pipeline）实现的战争迷雾系统，用于在游戏场景中渲染可见区域，模拟战争迷雾效果。该系统通过高效的渲染通道实现，支持多种迷雾类型和自定义设置。

### 2. 核心功能

- **基于视野（FOV）的战争迷雾**：根据单位的视野范围计算可见区域
- **简单圆形区域的战争迷雾**：以单位为中心的圆形可见区域
- **场景障碍物预计算**：支持考虑场景障碍物对视野的遮挡
- **战争迷雾纹理访问**：提供接口访问战争迷雾纹理，可用于制作具备战争迷雾效果的小地图
- **编辑器预览**：支持在编辑器下预览战争迷雾纹理信息
- **模糊效果**：可调整的迷雾边缘模糊效果，提升视觉体验

### 3. 系统架构

系统采用URP的ScriptableRendererFeature架构，主要由以下组件组成：

- **ScreenFogOfWarFeature**：URP渲染器特性，负责管理战争迷雾的渲染设置
- **ScreenFogOfWarPass**：具体的渲染通道实现，处理迷雾纹理的生成和模糊
- **Shader文件**：包含ScreenFogOfWarMap.shader、ScreenFogOfWarMask.shader和ScreenFogOfWarMaskBlur.shader
- **材质文件**：ScreenFogOfWarMap.mat和ScreenFogOfWarMask.mat

## 二、配置流程

### 1. 前提条件

- Unity 2019.4或更高版本
- 项目已配置Universal Render Pipeline (URP)
- 基本的Unity场景设置（包含主摄像机）

### 2. 导入系统

1. 将FogOfWar文件夹复制到项目的Assets目录下
2. 确保所有 shader 文件和材质文件都正确导入

### 3. 配置URP渲染器

1. 在Project窗口中找到您的URP渲染器资产（通常命名为`UniversalRenderPipelineAsset_Renderer`）
2. 双击打开渲染器设置
3. 在Inspector窗口中，点击"Add Renderer Feature"按钮
4. 从下拉菜单中选择"ScreenFogOfWarFeature"
5. 配置ScreenFogOfWarFeature的参数：

   | 参数 | 说明 | 默认值 |
   |------|------|--------|
   | Event | 渲染事件，决定何时执行迷雾渲染 | AfterRenderingOpaques |
   | layerMask | 要包含在迷雾计算中的图层 | -1 (全部图层) |
   | filterMode | 迷雾纹理的过滤模式 | Bilinear |
   | rtSize | 迷雾纹理的分辨率 | 512 |
   | shaderTag | 使用的shader标签 | FogOfWarMask |
   | blurStrength | 迷雾边缘模糊强度 | 5 |
   | gaussianIterations | 高斯模糊迭代次数 | 3 |

### 4. 添加必要组件

1. **主摄像机配置**：
   - 确保主摄像机使用URP渲染器

2. **探索者（Explorer）配置**：
   - 为需要探索视野的物体（己方单位）添加`FogOfWarExplorer`组件
   - 配置视野范围、角度等参数

3. **潜行者（Stalker）配置**：
   - 为在迷雾中不可见的物体（敌方单位）添加`FogOfWarStalker`组件
   - 配置相关参数

## 三、程序对接流程

### 1. 启用/禁用系统

在代码中通过以下方式启用或禁用战争迷雾系统：

```csharp
// 启用战争迷雾系统
GameApp.URP.ScreenFogOfWarFeature.EnableScreenFogOfWar(true);

// 禁用战争迷雾系统
GameApp.URP.ScreenFogOfWarFeature.EnableScreenFogOfWar(false);
```

### 2. 访问战争迷雾纹理

系统提供了访问战争迷雾纹理的接口，可用于制作小地图等功能：

```csharp
// 在Shader中访问战争迷雾纹理
// 使用内置的 _ScreenFogOfWarMaskTex 变量

// 示例Shader代码片段
uniform sampler2D _ScreenFogOfWarMaskTex;

void frag(v2f i, out float4 o: SV_Target)
{
    // 获取对应位置的迷雾值
    float fogValue = tex2D(_ScreenFogOfWarMaskTex, i.uv).r;
    // 根据迷雾值调整显示
    o.rgb = lerp(fogColor, visibleColor, fogValue);
    o.a = 1.0;
}
```

### 3. 自定义迷雾效果

#### 3.1 修改迷雾参数

可以通过修改ScreenFogOfWarFeature的设置来调整迷雾效果：

```csharp
// 获取ScreenFogOfWarFeature实例
var fogFeature = ScriptableObject.CreateInstance<GameApp.URP.ScreenFogOfWarFeature>();

// 修改参数
fogFeature.settings.rtSize = 1024; // 增加纹理分辨率
fogFeature.settings.blurStrength = 8; // 增加模糊强度
fogFeature.settings.gaussianIterations = 5; // 增加模糊迭代次数
```

#### 3.2 自定义Shader

系统支持自定义Shader来实现不同的迷雾效果。创建自定义Shader时，需要：

1. 确保Shader包含正确的shaderTag（默认为"FogOfWarMask"）
2. 实现必要的顶点和片段着色器逻辑
3. 创建对应的材质并分配给相关对象

### 4. 性能优化

1. **调整纹理分辨率**：根据场景大小和性能需求调整rtSize参数
2. **合理设置模糊参数**：减少模糊迭代次数可以提高性能
3. **图层过滤**：通过layerMask参数限制需要计算迷雾的物体
4. **合理使用探索者**：避免在场景中添加过多的FogOfWarExplorer组件

### 5. 示例代码

以下是一个完整的示例，展示如何在游戏中使用战争迷雾系统：

```csharp
using UnityEngine;
using GameApp.URP;

public class GameManager : MonoBehaviour
{
    void Start()
    {
        // 启用战争迷雾系统
        ScreenFogOfWarFeature.EnableScreenFogOfWar(true);
        
        // 初始化游戏单位
        InitializeUnits();
    }
    
    void InitializeUnits()
    {
        // 创建己方单位（带有探索者组件）
        GameObject playerUnit = Instantiate(playerPrefab);
        playerUnit.AddComponent<FogOfWarExplorer>();
        
        // 创建敌方单位（带有潜行者组件）
        GameObject enemyUnit = Instantiate(enemyPrefab);
        enemyUnit.AddComponent<FogOfWarStalker>();
    }
    
    void OnDisable()
    {
        // 禁用战争迷雾系统
        ScreenFogOfWarFeature.EnableScreenFogOfWar(false);
    }
}
```

## 四、常见问题与解决方案

### 1. 战争迷雾不显示

- 检查URP渲染器是否正确配置了ScreenFogOfWarFeature
- 确保已调用`ScreenFogOfWarFeature.EnableScreenFogOfWar(true)`
- 检查摄像机是否使用了正确的URP渲染器

### 2. 迷雾边缘不光滑

- 增加blurStrength和gaussianIterations参数值
- 确保使用了正确的模糊Shader

### 3. 性能问题

- 降低rtSize参数值
- 减少模糊迭代次数
- 优化场景中的单位数量和分布

### 4. 编辑器预览问题

- 确保在编辑器模式下启用了战争迷雾系统
- 检查场景视图的设置是否正确

## 五、总结

FogOfWar系统是一个功能完善、性能高效的战争迷雾实现，基于Unity的URP渲染管线，提供了灵活的配置选项和扩展接口。通过本文档的配置和使用指南，您可以快速将战争迷雾功能集成到您的游戏项目中，为玩家带来更加沉浸式的游戏体验。

如需更多高级功能和性能优化建议，请参考项目的源代码和相关文档。