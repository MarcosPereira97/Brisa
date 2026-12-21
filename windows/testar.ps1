# Teste de fumaça do Brisa para Windows: monta em Debug, abre o app com uma pasta de dados vazia
# (sem tocar no seu login) e confere, numa página pública do YouTube:
#   - o estilo e as regras (tela.js) carregaram sem erro
#   - a página só navega por http(s): file: e ms-settings: são barrados
#   - pedidos de permissão (localização) são negados
#   - um ajustes.json com valores inválidos não impede o app de abrir
# Com -VersaoFinal, também monta em Release e confere que o modo de depuração não existe nela
# (no CI; na sua máquina, a versão final abriria com a sua conta).
# Com -Evidencias <pasta>, guarda as fotos da abertura e da busca como carregaram (sem refresh e sem mouse).
# Uso: .\windows\testar.ps1 [-VersaoFinal] [-Evidencias <pasta>]     (sai com código 1 se algum item falhar)
param([switch]$VersaoFinal, [string]$Evidencias)
$ErrorActionPreference = 'Stop'
$aqui = Split-Path -Parent $MyInvocation.MyCommand.Path
dotnet build (Join-Path $aqui 'Brisa\Brisa.csproj') -c Debug -v q --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host 'Falhou ao montar'; exit 1 }

$base = Join-Path ([IO.Path]::GetTempPath()) ("brisa-teste-" + [guid]::NewGuid().ToString('N'))
$dados = Join-Path $base 'dados'; $dep = Join-Path $base 'depurar'
New-Item -ItemType Directory -Force $dados, $dep | Out-Null
# ajustes com valores fora da faixa: o app tem que abrir mesmo assim
'{ "Zoom": 0, "Idioma": "xx", "Janela": [1, 2] }' | Set-Content -Encoding utf8 (Join-Path $dados 'ajustes.json')

$env:BRISA_PASTA = $dados; $env:BRISA_DEPURAR = $dep
$exe = Join-Path $aqui 'Brisa\bin\Debug\net10.0-windows\Brisa.exe'
$app = Start-Process $exe -PassThru
$falhas = 0
function Confere($nome, $ok) { if ($ok) { Write-Host "  ok    $nome" } else { Write-Host "  FALHA $nome"; $script:falhas++ } }
# grava o pedido inteiro de uma vez (arquivo temporário + troca de nome): o app nunca lê um arquivo pela metade
function Escrever($pasta, $nome, $texto) {
  $tmp = Join-Path $pasta ($nome + '.tmp'); Set-Content -Encoding utf8 $tmp $texto
  Move-Item -Force $tmp (Join-Path $pasta $nome)
}
function Foto($nome) {
  if (-not $Evidencias) { return }
  New-Item -ItemType Directory -Force $Evidencias | Out-Null
  $foto = Join-Path $dep 'foto.png'; Remove-Item $foto -ErrorAction SilentlyContinue
  Escrever $dep 'foto' ''
  for ($i = 0; $i -lt 20 -and -not (Test-Path $foto); $i++) { Start-Sleep -Milliseconds 250 }
  Start-Sleep -Milliseconds 300
  if (Test-Path $foto) { Copy-Item $foto (Join-Path $Evidencias $nome) }
}
function Rodar($js, $espera = 3) {
  $r = Join-Path $dep 'resultado.txt'; Remove-Item $r -ErrorAction SilentlyContinue
  Escrever $dep 'comando.js' $js
  for ($i = 0; $i -lt $espera * 4 -and -not (Test-Path $r); $i++) { Start-Sleep -Milliseconds 250 }
  if (Test-Path $r) { (Get-Content -Raw $r).Trim() } else { '' }
}
try {
  Start-Sleep 8
  Confere 'abre com ajustes inválidos' (-not $app.HasExited)
  # a primeira tela tem que ter conteúdo sozinha: ninguém deu refresh nem mexeu o mouse até aqui
  $abertura = $null
  for ($i = 0; $i -lt 10 -and -not ($abertura -and $abertura.texto -gt 0); $i++) {
    $r = Rodar "JSON.stringify({url: location.pathname, texto: document.querySelector('ytd-browse:not([hidden])') ? document.querySelector('ytd-browse:not([hidden])').innerText.trim().length : 0})"
    if ($r -match '^"') { $abertura = $r | ConvertFrom-Json | ConvertFrom-Json } else { Start-Sleep 2 }
  }
  Confere ("abertura mostra conteúdo sem refresh (" + $abertura.url + ")") ($abertura.texto -gt 0)
  Foto 'abertura.png'

  # navega pra busca; no CI o primeiro pedido às vezes chega antes de a página inicial terminar e se perde,
  # então pede de novo até a busca estar aberta
  for ($i = 0; $i -lt 6; $i++) {
    Escrever $dep 'ir.txt' 'https://www.youtube.com/results?search_query=jazz'
    Start-Sleep 4
    if ((Rodar 'location.pathname') -match 'results') { break }
  }
  # espera a busca ter vídeos (até 30 s): no runner do CI o YouTube às vezes demora mais que na sua máquina
  $js = "JSON.stringify({tela: !!window.__tela, erros: window.__telaErros || null, cinema: typeof window.telaCinema, estilo: !!document.getElementById('tela-estilo'), cartoes: document.querySelectorAll('ytd-video-renderer, yt-lockup-view-model').length})"
  $estado = $null
  for ($i = 0; $i -lt 15 -and -not ($estado -and $estado.cartoes -gt 0); $i++) {
    Start-Sleep 2
    $r = Rodar $js
    if ($r -match '^"') { $estado = $r | ConvertFrom-Json | ConvertFrom-Json }
  }
  Confere 'tela.js carregou' ($estado.tela -and $estado.cinema -eq 'function')
  Confere 'sem erros no script injetado' ($null -ne $estado.erros -and $estado.erros.Count -eq 0)
  Confere 'estilo aplicado' $estado.estilo
  Confere 'busca mostra vídeos' ($estado.cartoes -gt 0)
  Foto ("busca-{0}-videos.png" -f [int]$estado.cartoes)
  if (-not ($estado.cartoes -gt 0)) {
    # o que o YouTube entregou no lugar (consentimento de cookies, "não sou um robô", layout novo...)
    Write-Host ("        página: " + (Rodar "JSON.stringify({url: location.href, titulo: document.title, texto: (document.body ? document.body.innerText : '').replace(/\s+/g, ' ').slice(0, 300)})"))
  }

  $antes = Rodar 'location.href'
  Rodar "location.href = 'file:///C:/Windows/win.ini'; 'foi'" | Out-Null; Start-Sleep 2
  Confere 'file: barrado' ((Rodar 'location.href') -eq $antes)
  Rodar "location.href = 'ms-settings:display'; 'foi'" | Out-Null; Start-Sleep 2
  Confere 'ms-settings: barrado' ((Rodar 'location.href') -eq $antes)

  # o ExecuteScript não espera Promise: pede a localização, guarda a resposta e lê depois
  Rodar "navigator.geolocation.getCurrentPosition(() => window.__geo = 'permitido', e => window.__geo = 'negado:' + e.code); 'pediu'" | Out-Null
  Start-Sleep 3
  $geo = Rodar 'window.__geo || "sem resposta"'
  Confere "localização negada ($geo)" ($geo -eq '"negado:1"')
} finally {
  if (-not $app.HasExited) { Stop-Process -Id $app.Id }
  Start-Sleep 2
  Remove-Item -Recurse -Force $base -ErrorAction SilentlyContinue
}

if ($VersaoFinal) {
  # A versão final tem que ignorar BRISA_DEPURAR: o comando.js não pode rodar nem gerar resultado.txt
  dotnet build (Join-Path $aqui 'Brisa\Brisa.csproj') -c Release -v q --nologo | Out-Null
  if ($LASTEXITCODE -ne 0) { Write-Host 'Falhou ao montar a versão final'; exit 1 }
  $dep2 = Join-Path ([IO.Path]::GetTempPath()) ("brisa-final-" + [guid]::NewGuid().ToString('N'))
  New-Item -ItemType Directory -Force $dep2 | Out-Null
  $env:BRISA_DEPURAR = $dep2; Remove-Item Env:BRISA_PASTA -ErrorAction SilentlyContinue
  $final = Start-Process (Join-Path $aqui 'Brisa\bin\Release\net10.0-windows\Brisa.exe') -PassThru
  try {
    Start-Sleep 10
    Escrever $dep2 'comando.js' "'rodou'"
    Start-Sleep 4
    Confere 'versão final abre' (-not $final.HasExited)
    Confere 'versão final sem modo de depuração' (-not (Test-Path (Join-Path $dep2 'resultado.txt')))
  } finally {
    if (-not $final.HasExited) { Stop-Process -Id $final.Id }
    Start-Sleep 2
    Remove-Item -Recurse -Force $dep2 -ErrorAction SilentlyContinue
  }
}
if ($falhas) { Write-Host "$falhas falha(s)"; exit 1 } else { Write-Host 'Tudo certo' }
