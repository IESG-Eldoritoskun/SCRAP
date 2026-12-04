param([switch]$CardsOnly)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
Set-Location -LiteralPath $projectRoot
$encoder=Join-Path $projectRoot 'Library/TrailerTools/imageio/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
$work=Join-Path $projectRoot 'Library/TrailerWork'
$segments=Join-Path $work 'segments'
$texts=Join-Path $work 'texts'
New-Item -ItemType Directory -Force $segments,$texts | Out-Null
$font='Assets/Fonts/Barlow/Barlow-SemiBold.ttf'
$body='Assets/Fonts/Barlow/Barlow-Regular.ttf'
function Encode([string[]]$Parameters) {
    & $encoder -hide_banner -loglevel error -y @Parameters
    if($LASTEXITCODE -ne 0){throw 'FFmpeg did not finish successfully'}
}
function TextFile([string]$Name,[string]$Value){
    [IO.File]::WriteAllText((Join-Path $texts "$Name.txt"),$Value,[Text.UTF8Encoding]::new($false))
    return "Library/TrailerWork/texts/$Name.txt"
}
function OutputArgs([string]$Output){
    return @('-an','-c:v','libx264','-preset','veryfast','-crf','19','-pix_fmt','yuv420p','-r','30','-threads','2','-movflags','+faststart',$Output)
}

# Four transparent plates reproduce the in-game studio mark; no generated gameplay.
Add-Type -AssemblyName System.Drawing
$plateColors=@('#A7CE7D','#F2E4CC','#46D6B8','#41463F')
$platePoints=@(
    @(-74,30,-28,70,-14,48,-46,16,-46,-30,-74,-16),
    @(-18,76,28,76,74,32,50,14,18,46,-6,46),
    @(74,14,74,-30,24,-76,8,-48,46,-14,46,0),
    @(4,-76,-28,-76,-74,-34,-48,-14,-18,-46,-10,-46)
)
for($i=0;$i -lt 4;$i++){
    $bitmap=[Drawing.Bitmap]::new(360,360)
    $graphics=[Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $vertices=[Collections.Generic.List[Drawing.PointF]]::new()
    for($p=0;$p -lt $platePoints[$i].Count;$p+=2){
        $vertices.Add([Drawing.PointF]::new(180+$platePoints[$i][$p]*1.7,180-$platePoints[$i][$p+1]*1.7))
    }
    $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($plateColors[$i]))
    $graphics.FillPolygon($brush,$vertices.ToArray());$brush.Dispose()
    if($i -eq 3){
        $core=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#FFB433'))
        $graphics.FillPolygon($core,[Drawing.PointF[]]@([Drawing.PointF]::new(180,146),[Drawing.PointF]::new(209,180),[Drawing.PointF]::new(180,214),[Drawing.PointF]::new(151,180)))
        $core.Dispose()
    }
    $bitmap.Save((Join-Path $work "plate-$i.png"),[Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose();$bitmap.Dispose()
}
$studio=TextFile studio 'SCRAP TEAM'
$presents=TextFile presenta 'P R E S E N T A'
$introInputs=@('-f','lavfi','-i','color=c=0x080E15:s=1920x1080:r=30:d=4')
for($i=0;$i -lt 4;$i++){$introInputs+=@('-loop','1','-i',"Library/TrailerWork/plate-$i.png")}
$filters='[0:v]format=rgba[b0];'
$offsetX=@(-200,100,200,-120);$offsetY=@(-40,-180,100,180)
for($i=0;$i -lt 4;$i++){
    $inputIndex=$i+1;$next=$i+1;$delay=($i*.1).ToString('0.0',[Globalization.CultureInfo]::InvariantCulture)
    $filters+="[$inputIndex`:v]format=rgba,fade=t=in:st=$delay`:d=0.8:alpha=1[p$i];"
    $filters+="[b$i][p$i]overlay=x='(W-w)/2+$($offsetX[$i])*(1-min(t/1.3,1))':y='220+$($offsetY[$i])*(1-min(t/1.3,1))':shortest=1[b$next];"
}
$filters+="[b4]drawtext=fontfile=$font`:textfile=$studio`:fontsize=78:fontcolor=0xF2E4CC:x=(w-tw)/2:y=620:alpha='min(max((t-1)/0.6,0),1)',drawbox=x=885:y=733:w=150:h=3:color=0xA7CE7D:t=fill,drawtext=fontfile=$body`:textfile=$presents`:fontsize=27:fontcolor=0xC8C1B2:x=(w-tw)/2:y=780:alpha='min(max((t-1.5)/0.6,0),1)',fade=t=out:st=3.7:d=0.3,format=yuv420p[v]"
Encode ($introInputs+@('-filter_complex_threads','1','-filter_complex',$filters,'-map','[v]','-t','4')+(OutputArgs "$segments/00_studio.mp4"))

function Card([string]$Name,[string]$Heading,[string]$Eyebrow,[int]$Duration){
    $headingFile=TextFile $Name $Heading
    $eyebrowFile=TextFile "$Name-small" $Eyebrow
    $fadeOut=($Duration-.35).ToString('0.00',[Globalization.CultureInfo]::InvariantCulture)
    $filter="drawtext=fontfile=$body`:textfile=$eyebrowFile`:fontsize=25:fontcolor=0x46D6B8:x=(w-tw)/2:y=390,drawtext=fontfile=$font`:textfile=$headingFile`:fontsize=62:fontcolor=0xF2E4CC:x=(w-tw)/2:y='500+16*(1-min(t/0.7,1))',drawbox=x=875:y=620:w=170:h=3:color=0xFFB433:t=fill,fade=t=in:st=0:d=0.3,fade=t=out:st=$fadeOut`:d=0.35"
    Encode (@('-f','lavfi','-i',"color=c=0x080E15:s=1920x1080:r=30:d=$Duration",'-vf',$filter,'-t',"$Duration")+(OutputArgs "$segments/$Name.mp4"))
}
Card '04_battery_card' 'TU ENERGÍA. TUS DECISIONES.' 'CADA RUTA TIENE UN PRECIO' 3
Card '08_enemy_card' 'NO TODAS LAS UNIDADES SON ALIADAS.' 'LA FÁBRICA SIGUE FUNCIONANDO' 3
Card '14_signal_card' '«NO RESTABLEZCAS EL ENLACE»' 'TRANSMISIÓN SIN IDENTIFICAR' 6

$endFooter=TextFile endfooter 'SCRAP TEAM   /   EN DESARROLLO'
$endFilter="scale=1920:1080:force_original_aspect_ratio=increase,crop=1920:1080,zoompan=z='1+0.00015*on':x='(iw-iw/zoom)/2':y='(ih-ih/zoom)/2':d=300:s=1920x1080:fps=30,drawbox=x=0:y=930:w=iw:h=150:color=0x080E15@0.88:t=fill,drawtext=fontfile=$font`:textfile=$endFooter`:fontsize=34:fontcolor=0xF2E4CC:x=(w-tw)/2:y=986,fade=t=in:st=0:d=0.5,fade=t=out:st=9:d=1"
Encode (@('-i','Assets/UI/MainMenu/Art/SCRAP_MenuBackground_LowPoly.png','-vf',$endFilter,'-t','10')+(OutputArgs "$segments/15_end.mp4"))
if($CardsOnly){Write-Output 'Cards ready';return}

function Shot([string]$Output,[string]$Source,[int]$Duration,[string]$Caption=''){
    $fadeOut=($Duration-.18).ToString('0.00',[Globalization.CultureInfo]::InvariantCulture)
    $filter="scale=1920:1080:flags=lanczos,setsar=1,fps=30,fade=t=in:st=0:d=0.18,fade=t=out:st=$fadeOut`:d=0.18"
    if($Source -eq '11_equipment'){$filter='vflip,'+$filter}
    if($Caption){
        $captionFile=TextFile $Output $Caption
        $filter+=",drawbox=x=0:y=850:w=iw:h=230:color=0x080E15@0.58:t=fill,drawbox=x=96:y=908:w=6:h=72:color=0xA7CE7D:t=fill,drawtext=fontfile=$font`:textfile=$captionFile`:fontsize=47:fontcolor=0xF2E4CC:x=128:y=920:alpha='min(max((t-0.3)/0.5,0),1)'"
    }
    Encode (@('-i',"Entregables/Trailer/Tomas/$Source.mp4",'-vf',$filter,'-t',"$Duration")+(OutputArgs "$segments/$Output.mp4"))
}
Shot '01_world' '01_world' 6 'LA FÁBRICA QUEDÓ EN SILENCIO.'
Shot '02_workshop' '02_workshop' 6
Shot '03_player' '03_player' 6 'TU ÚLTIMA ORDEN SIGUE ACTIVA.'
Shot '05_forest' '04_forest' 7
Shot '06_paths' '05_paths' 6 'EXPLORA.'
Shot '07_friendly' '06_friendly_v3' 5 'ENCUENTRA ALIADOS.'
Shot '09_heavy' '07_heavy' 6
Shot '10_combat' '08_combat_v3' 7
Shot '11_pulse' '09_pulse' 5 'RECUPERA. EQUIPA. SOBREVIVE.'
Shot '12_equipment' '11_equipment' 5
Shot '13_reactor' '10_reactor' 5

$ordered=@('00_studio','01_world','02_workshop','03_player','04_battery_card','05_forest','06_paths','07_friendly','08_enemy_card','09_heavy','10_combat','11_pulse','12_equipment','13_reactor','14_signal_card','15_end')
$concat=Join-Path $work 'timeline.ffconcat'
$lines=@('ffconcat version 1.0')+($ordered|ForEach-Object {"file 'segments/$_.mp4'"})
[IO.File]::WriteAllLines($concat,$lines,[Text.UTF8Encoding]::new($false))
Encode @('-f','concat','-safe','0','-i',$concat,'-c:v','copy','-an','-movflags','+faststart',"$work/montaje_sin_audio.mp4")

# The music and effects are from the same bank used by the game.
$audioInputs=@('-stream_loop','-1','-i','Assets/Resources/ScrapAudio/Score/Menu.mp3',
    '-stream_loop','-1','-i','Assets/Resources/ScrapAudio/Wind.wav',
    '-i','Assets/Resources/ScrapAudio/UI/Open.wav',
    '-i','Assets/Resources/ScrapAudio/Combat/ShotArc.wav',
    '-i','Assets/Resources/ScrapAudio/Combat/pulse.ogg',
    '-i','Assets/Resources/ScrapAudio/Immersion/BatteryDischarge.ogg')
$audio='[0:a]atrim=start=28:end=118,asetpts=PTS-STARTPTS,volume=0.5,afade=t=in:d=3,afade=t=out:st=85:d=5[music];'
$audio+='[1:a]atrim=duration=18,asetpts=PTS-STARTPTS,volume=0.06,afade=t=in:d=1,afade=t=out:st=16:d=2,adelay=25000|25000[wind];'
$audio+='[2:a]volume=0.28,adelay=1200|1200[logo];'
$audio+='[3:a]aresample=48000,atrim=duration=0.3,asetpts=PTS-STARTPTS,aloop=loop=22:size=14400,atrim=duration=7,volume=0.24,afade=t=out:st=6.7:d=0.3,adelay=52000|52000[shots];'
$audio+='[4:a]volume=0.5,adelay=59830|59830[pulse];'
$audio+='[5:a]volume=0.22,adelay=74200|74200[signal];'
$audio+='[music][wind][logo][shots][pulse][signal]amix=inputs=6:duration=longest:normalize=0,atrim=duration=90,loudnorm=I=-16:TP=-1.5:LRA=10[a]'
Encode ($audioInputs+@('-filter_complex_threads','1','-filter_complex',$audio,'-map','[a]','-t','90','-c:a','aac','-ar','48000','-ac','2','-b:a','192k',"$work/mezcla_audio.m4a"))
Encode @('-i',"$work/montaje_sin_audio.mp4",'-i',"$work/mezcla_audio.m4a",'-map','0:v:0','-map','1:a:0','-c','copy','-t','90','-movflags','+faststart',"$PSScriptRoot/SCRAP_Trailer_90s.mp4")
Write-Output "Trailer ready: $PSScriptRoot/SCRAP_Trailer_90s.mp4"
