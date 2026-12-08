# Turns a generated image (flat background) into a game texture and a size preview.
# Windows PowerShell 5.1 only (uses the built-in System.Drawing). Re-encoding drops any generator metadata.
#   .\Make-Icon.ps1 -Src ..\..\Art\incoming\meme_icon_a.png -Dst ..\..\Textures\UI\Memes\GM_GeneticMastery.png
param(
  [Parameter(Mandatory)] [string] $Src,
  [Parameter(Mandatory)] [string] $Dst,
  [int] $Size = 256,          # output is Size x Size
  [int] $Tolerance = 60,      # how far (sum of RGB differences) a pixel may be from the corner colour and still count as background
  [double] $Margin = 0.03,    # empty border around the content, as a fraction
  [string] $Preview = ""      # optional: PNG showing the icon at 128/96/64/48/32 px on dark UI grey
)
Add-Type -Path (Join-Path $PSScriptRoot "IconTool.cs") -ReferencedAssemblies System.Drawing
[IconTool]::Make((Resolve-Path $Src).Path, [IO.Path]::GetFullPath($Dst), $Size, $Tolerance, $Margin)
if ($Preview) { [IconTool]::Preview([IO.Path]::GetFullPath($Dst), [IO.Path]::GetFullPath($Preview)) }
