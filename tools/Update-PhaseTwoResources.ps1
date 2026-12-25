param([string]$JsonPath = "$PSScriptRoot/phase2-translations.json")
$ErrorActionPreference='Stop'
$rows=Get-Content -LiteralPath $JsonPath -Raw|ConvertFrom-Json
$root=Split-Path -Parent $PSScriptRoot
foreach($pair in @(@('tr-TR',1),@('en-US',2),@('ja-JP',3),@('',2))){
    $suffix=if($pair[0]){'.'+$pair[0]}else{''}
    $file=Join-Path $root ('Stayholm/Resources/SharedResource'+$suffix+'.resx')
    $xml=[System.Xml.Linq.XDocument]::Load($file)
    foreach($row in $rows){
        $node=$xml.Root.Elements('data')|Where-Object {$_.Attribute('name').Value -eq [string]$row[0]}|Select-Object -First 1
        if($null -eq $node){$node=[System.Xml.Linq.XElement]::new([System.Xml.Linq.XName]'data');$node.SetAttributeValue('name',[string]$row[0]);$node.SetAttributeValue([System.Xml.Linq.XNamespace]::Xml.GetName('space'),'preserve');$xml.Root.Add($node)}
        $node.SetElementValue('value',[string]$row[[int]$pair[1]])
    }
    $xml.Save($file)
}

