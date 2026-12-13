$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$folder = Split-Path -Parent $MyInvocation.MyCommand.Path
$output = Join-Path $folder 'Presentation.pptx'

if (Test-Path $output) {
    Remove-Item $output -Force
}

function Escape-Xml {
    param([string]$Value)
    return $Value.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;').Replace('"', '&quot;').Replace("'", '&apos;')
}

function New-Paragraph {
    param(
        [string]$Text,
        [int]$Size,
        [int]$Bold,
        [string]$Color,
        [string]$Font
    )
    $safe = Escape-Xml $Text
    return '<a:p><a:pPr algn="l"/><a:r><a:rPr lang="fr-FR" sz="{0}" b="{1}"><a:solidFill><a:srgbClr val="{2}"/></a:solidFill><a:latin typeface="{3}"/></a:rPr><a:t>{4}</a:t></a:r></a:p>' -f $Size, $Bold, $Color, $Font, $safe
}

function New-TextShape {
    param(
        [int]$Id,
        [string]$Name,
        [int]$X,
        [int]$Y,
        [int]$Cx,
        [int]$Cy,
        [string]$Paragraphs,
        [string]$Anchor
    )
    return @"
    <p:sp>
      <p:nvSpPr>
        <p:cNvPr id="$Id" name="$Name"/>
        <p:cNvSpPr txBox="1"/>
        <p:nvPr/>
      </p:nvSpPr>
      <p:spPr>
        <a:xfrm><a:off x="$X" y="$Y"/><a:ext cx="$Cx" cy="$Cy"/></a:xfrm>
        <a:prstGeom prst="rect"><a:avLst/></a:prstGeom>
        <a:noFill/>
        <a:ln><a:noFill/></a:ln>
      </p:spPr>
      <p:txBody>
        <a:bodyPr wrap="square" lIns="0" tIns="0" rIns="0" bIns="0" anchor="$Anchor"/>
        <a:lstStyle/>
        $Paragraphs
      </p:txBody>
    </p:sp>
"@
}

$slides = @(
    @{ Title = 'Hotel Reservation'; Lines = @('Application hoteliere complete', 'WPF MVVM + ASP.NET Core MVC + EF Core + SQL Server Express', 'Code source, rapport et presentation') },
    @{ Title = 'Contexte et objectifs'; Lines = @('- Informatiser la gestion des reservations hotelieres', '- Deux publics : personnel (back-office Windows) et clients (web)', '- Centraliser la logique metier dans une couche reuseable', '- Produire PDF, QR Code, emails, logs, import/export') },
    @{ Title = 'Architecture globale'; Lines = @('- Domain : entites et enumerations', '- Application : DTOs, services, interfaces, regles de requete', '- Infrastructure : EF Core, Identity, PDF, QR, SMTP, Excel/CSV, Serilog', '- Web : ASP.NET Core MVC (front-office)', '- Desktop : WPF MVVM (back-office)') },
    @{ Title = 'Modele de donnees'; Lines = @('- Client, Employee, ApplicationUser', '- RoomType, RoomImage, SeasonalRate, Room', '- Reservation, Payment, Alert', '- Relations et contraintes configurees avec Fluent API', '- Colonnes decimales en decimal(18,2)') },
    @{ Title = 'Back-office WPF'; Lines = @('- Connexion avec roles', '- Tableau de bord : reservations, revenus, alertes', '- CRUD clients, employes, chambres, tarifs, images', '- Comptes du personnel : creation, roles, activation', '- Suivi des reservations et des paiements', '- Recherche, tri, pagination dans les listes') },
    @{ Title = 'Front-office MVC'; Lines = @('- Inscription et connexion client', '- Recherche de chambres disponibles', '- Reservation avec calcul du prix et controle des chevauchements', '- Consultation, annulation, PDF et QR Code', '- Tokens antiforgery sur les formulaires') },
    @{ Title = 'Services transversaux'; Lines = @('- QuestPDF : bon de reservation', '- QRCoder : QR Code de check-in', '- MailKit : confirmation asynchrone avec PDF joint', '- ClosedXML / CSV : import et export', '- Serilog : logs quotidiens') },
    @{ Title = 'Authentification et securite'; Lines = @('- ASP.NET Core Identity avec cles int', '- Roles : Admin, Manager, Receptionist, Client', '- Cookies d authentification', '- Acces aux reservations filtre par utilisateur ou role') },
    @{ Title = 'Installation'; Lines = @('dotnet restore HotelReservation.slnx', 'dotnet build HotelReservation.slnx', 'dotnet run --project src/HotelReservation.Web/HotelReservation.Web.csproj', 'dotnet run --project src/HotelReservation.Desktop/HotelReservation.Desktop.csproj', 'Base : Server=.\SQLEXPRESS;Database=HotelReservation') },
    @{ Title = 'Tests et resultats'; Lines = @('- Build : 0 erreur, 0 avertissement', '- Pages publiques : HTTP 200', '- Route privee : redirection vers login', '- Connexion + creation de reservation : OK', '- PDF : HTTP 200 application/pdf', '- QR : HTTP 200 image/png', '- Gestion des utilisateurs : creation / desactivation', '- Seed SQL Server Express : OK') },
    @{ Title = 'Limites et ameliorations'; Lines = @('- Migrations EF Core a ajouter pour la production', '- Tests automatises a etendre', '- Vraies photos de chambres et SMTP reel', '- Graphiques de revenus dans le tableau de bord', '- Export/import etendu a dautres entites') },
    @{ Title = 'Conclusion'; Lines = @('- Application complete et fonctionnelle', '- Architecture propre et reuseable', '- Cycle reservation -> confirmation -> PDF/QR valide', '- Prete pour evolution et mise en production') }
)

$zip = [System.IO.Compression.ZipFile]::Open($output, [System.IO.Compression.ZipArchiveMode]::Create)

function Add-Entry {
    param(
        [string]$Name,
        [string]$Content
    )
    $entry = $zip.CreateEntry($Name, [System.IO.Compression.CompressionLevel]::Optimal)
    $stream = $entry.Open()
    try {
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($Content)
        $stream.Write($bytes, 0, $bytes.Length)
    }
    finally {
        $stream.Dispose()
    }
}

try {
    $slideOverrides = for ($i = 1; $i -le $slides.Count; $i++) {
        '<Override PartName="/ppt/slides/slide{0}.xml" ContentType="application/vnd.openxmlformats-officedocument.presentationml.slide+xml"/>' -f $i
    }
    $presentationSlideRels = for ($i = 1; $i -le $slides.Count; $i++) {
        '<Relationship Id="rId{0}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/slide" Target="slides/slide{1}.xml"/>' -f ($i + 2), $i
    }
    $slideIdList = for ($i = 1; $i -le $slides.Count; $i++) {
        '<p:sldId id="{0}" r:id="rId{1}"/>' -f (255 + $i), ($i + 2)
    }

    $contentTypes = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/ppt/presentation.xml" ContentType="application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml"/>
  <Override PartName="/ppt/slideMasters/slideMaster1.xml" ContentType="application/vnd.openxmlformats-officedocument.presentationml.slideMaster+xml"/>
  <Override PartName="/ppt/slideLayouts/slideLayout1.xml" ContentType="application/vnd.openxmlformats-officedocument.presentationml.slideLayout+xml"/>
  <Override PartName="/ppt/theme/theme1.xml" ContentType="application/vnd.openxmlformats-officedocument.theme+xml"/>
  $($slideOverrides -join "`n")
  <Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/>
  <Override PartName="/docProps/app.xml" ContentType="application/vnd.openxmlformats-officedocument.extended-properties+xml"/>
</Types>
"@

    $rootRels = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="ppt/presentation.xml"/>
  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/>
  <Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties" Target="docProps/app.xml"/>
</Relationships>
"@

    $presentation = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<p:presentation xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:p="http://schemas.openxmlformats.org/presentationml/2006/main" saveSubsetFonts="1">
  <p:sldMasterIdLst>
    <p:sldMasterId id="2147483648" r:id="rId1"/>
  </p:sldMasterIdLst>
  <p:sldIdLst>
    $($slideIdList -join "`n")
  </p:sldIdLst>
  <p:sldSz cx="12192000" cy="6858000" type="screen16x9"/>
  <p:notesSz cx="6858000" cy="9144000"/>
  <p:defaultTextStyle>
    <a:defPPr><a:defRPr lang="fr-FR"/></a:defPPr>
  </p:defaultTextStyle>
</p:presentation>
"@

    $presentationRels = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideMaster" Target="slideMasters/slideMaster1.xml"/>
  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/theme" Target="theme/theme1.xml"/>
  $($presentationSlideRels -join "`n")
</Relationships>
"@

    $slideMaster = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<p:sldMaster xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:p="http://schemas.openxmlformats.org/presentationml/2006/main">
  <p:cSld>
    <p:bg><p:bgPr><a:solidFill><a:srgbClr val="FFFFFF"/></a:solidFill><a:effectLst/></p:bgPr></p:bg>
    <p:spTree>
      <p:nvGrpSpPr><p:cNvPr id="1" name=""/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr>
      <p:grpSpPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="0" cy="0"/><a:chOff x="0" y="0"/><a:chExt cx="0" cy="0"/></a:xfrm></p:grpSpPr>
    </p:spTree>
  </p:cSld>
  <p:clrMap bg1="lt1" tx1="dk1" bg2="lt2" tx2="dk2" accent1="accent1" accent2="accent2" accent3="accent3" accent4="accent4" accent5="accent5" accent6="accent6" hlink="hlink" folHlink="folHlink"/>
  <p:sldLayoutIdLst>
    <p:sldLayoutId id="2147483649" r:id="rId1"/>
  </p:sldLayoutIdLst>
  <p:txStyles>
    <p:titleStyle><a:lvl1pPr algn="l"><a:defRPr sz="3000" b="1"/></a:lvl1pPr></p:titleStyle>
    <p:bodyStyle><a:lvl1pPr><a:defRPr sz="1800"/></a:lvl1pPr></p:bodyStyle>
    <p:otherStyle><a:lvl1pPr><a:defRPr sz="1800"/></a:lvl1pPr></p:otherStyle>
  </p:txStyles>
</p:sldMaster>
"@

    $slideMasterRels = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideLayout" Target="../slideLayouts/slideLayout1.xml"/>
  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/theme" Target="../theme/theme1.xml"/>
</Relationships>
"@

    $slideLayout = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<p:sldLayout xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:p="http://schemas.openxmlformats.org/presentationml/2006/main" type="blank" preserve="1">
  <p:cSld name="Blank">
    <p:spTree>
      <p:nvGrpSpPr><p:cNvPr id="1" name=""/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr>
      <p:grpSpPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="0" cy="0"/><a:chOff x="0" y="0"/><a:chExt cx="0" cy="0"/></a:xfrm></p:grpSpPr>
    </p:spTree>
  </p:cSld>
  <p:clrMapOvr><a:masterClrMapping/></p:clrMapOvr>
</p:sldLayout>
"@

    $slideLayoutRels = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideMaster" Target="../slideMasters/slideMaster1.xml"/>
</Relationships>
"@

    $theme = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<a:theme xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" name="Hotel">
  <a:themeElements>
    <a:clrScheme name="Hotel">
      <a:dk1><a:sysClr val="windowText" lastClr="000000"/></a:dk1>
      <a:lt1><a:sysClr val="window" lastClr="FFFFFF"/></a:lt1>
      <a:dk2><a:srgbClr val="44546A"/></a:dk2>
      <a:lt2><a:srgbClr val="E7E6E6"/></a:lt2>
      <a:accent1><a:srgbClr val="0D6EFD"/></a:accent1>
      <a:accent2><a:srgbClr val="198754"/></a:accent2>
      <a:accent3><a:srgbClr val="DC3545"/></a:accent3>
      <a:accent4><a:srgbClr val="FFC107"/></a:accent4>
      <a:accent5><a:srgbClr val="6F42C1"/></a:accent5>
      <a:accent6><a:srgbClr val="20C997"/></a:accent6>
      <a:hlink><a:srgbClr val="0563C1"/></a:hlink>
      <a:folHlink><a:srgbClr val="954F72"/></a:folHlink>
    </a:clrScheme>
    <a:fontScheme name="Hotel">
      <a:majorFont><a:latin typeface="Aptos Display"/><a:ea typeface=""/><a:cs typeface=""/></a:majorFont>
      <a:minorFont><a:latin typeface="Aptos"/><a:ea typeface=""/><a:cs typeface=""/></a:minorFont>
    </a:fontScheme>
    <a:fmtScheme name="Hotel">
      <a:fillStyleLst>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
      </a:fillStyleLst>
      <a:lnStyleLst>
        <a:ln w="6350" cap="flat" cmpd="sng" algn="ctr"><a:solidFill><a:schemeClr val="phClr"/></a:solidFill><a:prstDash val="solid"/></a:ln>
        <a:ln w="12700" cap="flat" cmpd="sng" algn="ctr"><a:solidFill><a:schemeClr val="phClr"/></a:solidFill><a:prstDash val="solid"/></a:ln>
        <a:ln w="19050" cap="flat" cmpd="sng" algn="ctr"><a:solidFill><a:schemeClr val="phClr"/></a:solidFill><a:prstDash val="solid"/></a:ln>
      </a:lnStyleLst>
      <a:effectStyleLst>
        <a:effectStyle><a:effectLst/></a:effectStyle>
        <a:effectStyle><a:effectLst/></a:effectStyle>
        <a:effectStyle><a:effectLst/></a:effectStyle>
      </a:effectStyleLst>
      <a:bgFillStyleLst>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
        <a:solidFill><a:schemeClr val="phClr"/></a:solidFill>
      </a:bgFillStyleLst>
    </a:fmtScheme>
  </a:themeElements>
</a:theme>
"@

    $core = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties" xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:dcterms="http://purl.org/dc/terms/" xmlns:dcmitype="http://purl.org/dc/dcmitype/" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  <dc:title>Hotel Reservation</dc:title>
  <dc:subject>Projet .NET complet</dc:subject>
  <dc:creator>Hotel Reservation</dc:creator>
  <cp:lastModifiedBy>Hotel Reservation</cp:lastModifiedBy>
  <dcterms:created xsi:type="dcterms:W3CDTF">2026-12-01T00:00:00Z</dcterms:created>
  <dcterms:modified xsi:type="dcterms:W3CDTF">2026-12-01T00:00:00Z</dcterms:modified>
</cp:coreProperties>
"@

    $app = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Properties xmlns="http://schemas.openxmlformats.org/officeDocument/2006/extended-properties" xmlns:vt="http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes">
  <Application>Microsoft Office PowerPoint</Application>
  <PresentationFormat>On-screen Show (16:9)</PresentationFormat>
  <Slides>$($slides.Count)</Slides>
  <Notes>0</Notes>
  <HiddenSlides>0</HiddenSlides>
  <Company>Hotel Reservation</Company>
  <LinksUpToDate>false</LinksUpToDate>
</Properties>
"@

    Add-Entry -Name '[Content_Types].xml' -Content $contentTypes
    Add-Entry -Name '_rels/.rels' -Content $rootRels
    Add-Entry -Name 'docProps/core.xml' -Content $core
    Add-Entry -Name 'docProps/app.xml' -Content $app
    Add-Entry -Name 'ppt/presentation.xml' -Content $presentation
    Add-Entry -Name 'ppt/_rels/presentation.xml.rels' -Content $presentationRels
    Add-Entry -Name 'ppt/slideMasters/slideMaster1.xml' -Content $slideMaster
    Add-Entry -Name 'ppt/slideMasters/_rels/slideMaster1.xml.rels' -Content $slideMasterRels
    Add-Entry -Name 'ppt/slideLayouts/slideLayout1.xml' -Content $slideLayout
    Add-Entry -Name 'ppt/slideLayouts/_rels/slideLayout1.xml.rels' -Content $slideLayoutRels
    Add-Entry -Name 'ppt/theme/theme1.xml' -Content $theme

    for ($i = 1; $i -le $slides.Count; $i++) {
        $slide = $slides[$i - 1]

        $titleParagraphs = New-Paragraph -Text $slide.Title -Size 3000 -Bold 1 -Color '0D6EFD' -Font 'Aptos Display'
        $bodyParagraphs = ($slide.Lines | ForEach-Object {
            New-Paragraph -Text $_ -Size 1800 -Bold 0 -Color '3F3F3F' -Font 'Aptos'
        }) -join ''
        $footerParagraphs = New-Paragraph -Text 'Hotel Reservation - .NET project' -Size 1000 -Bold 0 -Color '999999' -Font 'Aptos'

        $accentShape = @"
    <p:sp>
      <p:nvSpPr><p:cNvPr id="2" name="Accent"/><p:cNvSpPr/><p:nvPr/></p:nvSpPr>
      <p:spPr>
        <a:xfrm><a:off x="0" y="0"/><a:ext cx="12192000" cy="76200"/></a:xfrm>
        <a:prstGeom prst="rect"><a:avLst/></a:prstGeom>
        <a:solidFill><a:srgbClr val="0D6EFD"/></a:solidFill>
        <a:ln><a:noFill/></a:ln>
      </p:spPr>
    </p:sp>
"@

        $titleShape = New-TextShape -Id 3 -Name 'Title' -X 609600 -Y 381000 -Cx 10972800 -Cy 838200 -Paragraphs $titleParagraphs -Anchor 'ctr'
        $bodyShape = New-TextShape -Id 4 -Name 'Body' -X 609600 -Y 1320000 -Cx 10972800 -Cy 4600000 -Paragraphs $bodyParagraphs -Anchor 't'
        $footerShape = New-TextShape -Id 5 -Name 'Footer' -X 609600 -Y 6240000 -Cx 10972800 -Cy 320000 -Paragraphs $footerParagraphs -Anchor 'ctr'

        $slideXml = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<p:sld xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:p="http://schemas.openxmlformats.org/presentationml/2006/main">
  <p:cSld>
    <p:spTree>
      <p:nvGrpSpPr><p:cNvPr id="1" name=""/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr>
      <p:grpSpPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="0" cy="0"/><a:chOff x="0" y="0"/><a:chExt cx="0" cy="0"/></a:xfrm></p:grpSpPr>
      $accentShape
      $titleShape
      $bodyShape
      $footerShape
    </p:spTree>
  </p:cSld>
  <p:clrMapOvr><a:masterClrMapping/></p:clrMapOvr>
</p:sld>
"@

        $slideRels = @"
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideLayout" Target="../slideLayouts/slideLayout1.xml"/>
</Relationships>
"@

        Add-Entry -Name "ppt/slides/slide$i.xml" -Content $slideXml
        Add-Entry -Name "ppt/slides/_rels/slide$i.xml.rels" -Content $slideRels
    }

    Write-Host "Presentation generated: $output"
}
finally {
    $zip.Dispose()
}
