-- LyricShot: liga a bebedeira do PUKEY GODDESS SHOT TRICK ao overlay "Lyric Shot".
--
-- F7  = tira uma "foto" das variáveis numéricas do personagem/jogo e salva em
--       %TEMP%\LyricShot_descobertas.txt. Aperte F7, tome um shot, aperte F7 de novo:
--       o arquivo mostra no topo o que MUDOU entre as duas fotos (a bebedeira deve estar lá).
--
-- Depois de descobrir, preencha CAMINHO abaixo e aperte Ctrl+R no jogo para recarregar.

local UEHelpers = require("UEHelpers")

-- ===================== CONFIGURAÇÃO =====================
local CAMINHO = "pawn.DrinkerStatus.AlcoholCurrentPercent"   -- descoberto com F7: já vai de 0 a 1
local MAXIMO  = 0    -- valor que significa 100% bêbado (0 = automático: até 1 vira fração, acima disso divide por 100)
local ABRIR_OVERLAY = true   -- abre a letra (overlay) sozinha quando o jogo inicia
-- ========================================================

-- pasta deste mod (…\Mods\LyricShot)
local function modDir()
    local ok, src = pcall(function() return debug.getinfo(1, "S").source end)
    src = (ok and type(src) == "string") and src:gsub("^@", "") or ""
    local dir = src:match("^(.*)[\\/][Ss]cripts[\\/][^\\/]*$")
    if dir and dir ~= "" then return dir end
    return "ue4ss\\Mods\\LyricShot"   -- reserva: relativo à pasta Binaries\Win64 do jogo (onde o UE4SS roda)
end

local function abrirOverlay()
    local ps1 = modDir() .. "\\overlay\\LyricShot.ps1"
    local f = io.open(ps1, "r")
    if not f then print("[LyricShot] overlay não encontrado em " .. ps1 .. "\n"); return end
    f:close()
    -- o próprio overlay impede duas cópias abertas; -ComJogo fecha ele junto com o jogo
    local cmd = 'start "" /min powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -WindowStyle Hidden -File "' .. ps1 .. '" -ComJogo'
    local ok, err = pcall(os.execute, cmd)
    if ok then print("[LyricShot] overlay aberto\n") else print("[LyricShot] não consegui abrir o overlay: " .. tostring(err) .. "\n") end
end
if ABRIR_OVERLAY then
    local ok, err = pcall(abrirOverlay)
    if not ok then print("[LyricShot] erro ao abrir overlay: " .. tostring(err) .. "\n") end
end

local TEMP  = os.getenv("TEMP") or "."
local SAIDA = TEMP .. "\\LyricShot_jogo.txt"
local DESC  = TEMP .. "\\LyricShot_descobertas.txt"

local NUMERIC = {
    FloatProperty = true, DoubleProperty = true, IntProperty = true, Int64Property = true,
    ByteProperty = true, BoolProperty = true, UInt32Property = true, Int16Property = true,
}
-- classes da própria Unreal: as variáveis delas não interessam
local BASE = {
    Object = true, Actor = true, Pawn = true, Character = true, Controller = true, PlayerController = true,
    PlayerState = true, Info = true, GameStateBase = true, GameState = true, GameInstance = true,
    ActorComponent = true, SceneComponent = true, PrimitiveComponent = true, MeshComponent = true,
    SkinnedMeshComponent = true, SkeletalMeshComponent = true, CharacterMovementComponent = true,
    PawnMovementComponent = true, NavMovementComponent = true, MovementComponent = true,
    CapsuleComponent = true, ShapeComponent = true, CameraComponent = true, SpringArmComponent = true,
    AudioComponent = true, InputComponent = true, EnhancedInputComponent = true, ChildActorComponent = true,
}
local SUSPEITOS = { "drunk", "alcohol", "alcool", "álcool", "shot", "drink", "sake", "beer", "vomit", "puke",
                    "pukey", "intox", "tipsy", "booze", "liquor", "gauge", "nause", "dizzy", "bebad", "ebri" }

local cache = {}

local function valid(o)
    if o == nil or type(o) ~= "userdata" then return false end
    local ok, r = pcall(function() return o:IsValid() end)
    return ok and r == true
end

local function getRoots()
    local roots = {}
    local pc = UEHelpers.GetPlayerController()
    if valid(pc) then
        roots.controller = pc
        local ok, pawn = pcall(function() return pc.Pawn end)
        if ok and valid(pawn) then roots.pawn = pawn end
        local ok2, ps = pcall(function() return pc.PlayerState end)
        if ok2 and valid(ps) then roots.playerstate = ps end
    end
    if not valid(cache.gamestate) then cache.gamestate = FindFirstOf("GameStateBase") end
    if valid(cache.gamestate) then roots.gamestate = cache.gamestate end
    if not valid(cache.gameinstance) then cache.gameinstance = FindFirstOf("GameInstance") end
    if valid(cache.gameinstance) then roots.gameinstance = cache.gameinstance end
    return roots
end

local function forEachProp(obj, fn)
    local cls = obj:GetClass()
    while valid(cls) do
        if BASE[cls:GetFName():ToString()] then break end
        cls:ForEachProperty(function(prop)
            fn(prop:GetFName():ToString(), prop:GetClass():GetFName():ToString())
        end)
        cls = cls:GetSuperStruct()
    end
end

local function read(obj, name)
    local ok, v = pcall(function() return obj[name] end)
    if ok then return v end
    return nil
end

local function snapshot()
    local snap, order = {}, {}
    local function add(path, v, t)
        if v == nil then return end
        if snap[path] == nil then table.insert(order, path) end
        snap[path] = { v = v, t = t }
    end
    for rootName, root in pairs(getRoots()) do
        local rootShort = (root:GetFullName():match("([^%.:]+)$")) or ""
        forEachProp(root, function(name, ptype)
            if NUMERIC[ptype] then
                add(rootName .. "." .. name, read(root, name), ptype)
            elseif ptype == "ObjectProperty" then
                local sub = read(root, name)
                -- só entra em componentes/objetos que pertencem a esse ator
                if valid(sub) and rootShort ~= "" and sub:GetFullName():find(rootShort, 1, true) then
                    forEachProp(sub, function(n2, t2)
                        if NUMERIC[t2] then add(rootName .. "." .. name .. "." .. n2, read(sub, n2), t2) end
                    end)
                end
            end
        end)
    end
    table.sort(order)
    return snap, order
end

local function isSuspeito(path)
    local p = path:lower()
    for _, k in ipairs(SUSPEITOS) do if p:find(k, 1, true) then return true end end
    return false
end

local function fmt(v)
    if type(v) == "boolean" then return v and "true" or "false" end
    if type(v) == "number" then return string.format("%.4g", v) end
    return tostring(v)
end

local anterior = nil

RegisterKeyBind(Key.F7, function()
    ExecuteInGameThread(function()
        local ok, err = pcall(function()
            local snap, order = snapshot()
            local f = io.open(DESC, "w")
            if not f then print("[LyricShot] não consegui escrever " .. DESC .. "\n"); return end
            f:write("LyricShot - descobertas  (" .. os.date("%H:%M:%S") .. ")\n")
            f:write("Variáveis lidas: " .. #order .. "\n\n")

            f:write("=== MUDARAM desde o último F7 ===\n")
            if anterior == nil then
                f:write("(primeira foto: tome um shot e aperte F7 de novo)\n")
            else
                for _, path in ipairs(order) do
                    local a = anterior[path]
                    if a ~= nil and a.v ~= snap[path].v then
                        f:write(string.format("%-60s %s -> %s  (%s)\n", path, fmt(a.v), fmt(snap[path].v), snap[path].t))
                    end
                end
            end

            f:write("\n=== Nomes suspeitos ===\n")
            for _, path in ipairs(order) do
                if isSuspeito(path) then f:write(string.format("%-60s %s  (%s)\n", path, fmt(snap[path].v), snap[path].t)) end
            end

            f:write("\n=== Todas ===\n")
            for _, path in ipairs(order) do
                f:write(string.format("%-60s %s  (%s)\n", path, fmt(snap[path].v), snap[path].t))
            end
            f:close()
            anterior = snap
            print("[LyricShot] " .. #order .. " variáveis salvas em " .. DESC .. "\n")
        end)
        if not ok then print("[LyricShot] erro no F7: " .. tostring(err) .. "\n") end
    end)
end)

-- F8 = abre/fecha o painel do Lyric Shot (fontes, volume do jogo x sua música)
local CMD = TEMP .. "\\LyricShot_cmd.txt"
RegisterKeyBind(Key.F8, function()
    pcall(function()
        local f = io.open(CMD, "w")
        if f then f:write("painel\n"); f:close() end
    end)
end)

-- ===================== CÂMERA DANÇA COM A MÚSICA =====================
-- O overlay escreve a batida em %TEMP%\LyricShot_batida.txt (~80x por segundo):
--   seq;pulso;fase;vibe;energia;grave;bebedeira;força;bpm;ativo;tempo
-- Aqui a gente mexe no FOV (zoom) da câmera do jogador: soco no batidão, respiração na calma,
-- balanço quando bêbada. Ao parar, a câmera volta pro zoom do próprio jogo.
local BATIDA = TEMP .. "\\LyricShot_batida.txt"
local CAMSTATUS = TEMP .. "\\LyricShot_camera.txt"
local cam = { locked = false, base = nil, lastSeq = nil, lastSeqAt = 0, rebaseAt = 0, rebasing = false, unlockedAt = -1,
              statusAt = 0, metodo = "aguardando a música", ticks = 0, erro = nil }
-- relógio: os.clock() do Lua conta tempo de CPU (corre rápido num jogo com várias threads), então contamos os ticks de 16 ms
local function relogio() return cam.ticks * 0.016 end

local function lerBatida()
    local f = io.open(BATIDA, "r")
    if not f then return nil end
    local s = f:read("*l"); f:close()
    if not s then return nil end
    local v = {}
    for x in s:gmatch("[^;]+") do v[#v + 1] = tonumber(x) end
    if #v < 11 then return nil end
    return { seq = v[1], pulso = v[2], fase = v[3], vibe = v[4], energia = v[5], grave = v[6],
             bebedeira = v[7], forca = v[8], bpm = v[9], ativo = v[10] == 1, t = v[11] or 0 }
end

local function pcmAtual()
    local pc = UEHelpers.GetPlayerController()
    if not valid(pc) then return nil, nil end
    local ok, pcm = pcall(function() return pc.PlayerCameraManager end)
    if ok and valid(pcm) then return pc, pcm end
    return pc, nil
end

-- ---------- de onde vem a câmera e quanto ela mostra DE VERDADE
-- O jogo usa o sistema "Gameplay Cameras" da Unreal 5. Mudar só o LockedFOV não garante nada, então
-- a gente mede o FOV que a câmera realmente renderizou (o "cache" do PlayerCameraManager) pra saber
-- se o método funcionou.
local CamClass = nil
local function camComp(pc)
    local vt = nil
    pcall(function() vt = pc:GetViewTarget() end)
    if not valid(vt) then pcall(function() vt = pc.Pawn end) end
    if not valid(vt) then return nil, nil end
    local c = nil
    pcall(function() local g = vt.GameplayCamera; if valid(g) then c = g.OutputCameraComponent end end)
    if not valid(c) then
        if not valid(CamClass) then CamClass = StaticFindObject("/Script/Engine.CameraComponent") end
        if valid(CamClass) then pcall(function() c = vt:GetComponentByClass(CamClass) end) end
    end
    if not valid(c) then c = nil end
    return c, vt
end

local function num(v) if type(v) == "number" then return v end return nil end

-- FOV, projeção (0 perspectiva, 1 ortográfica) e largura ortográfica que a câmera usou no último quadro
local function visaoReal(pcm)
    local fov, modo, ow
    local function de(v) fov = num(v.FOV); modo = num(v.ProjectionMode); ow = num(v.OrthoWidth) end
    pcall(function() de(pcm:GetCameraCacheView()) end)
    if not fov then pcall(function() de(pcm.CameraCachePrivate.POV) end) end
    if not fov then pcall(function() de(pcm.ViewTarget.POV) end) end
    return fov, modo or 0, ow
end

-- métodos pra mexer no zoom; cada um sabe aplicar um valor e devolver a câmera pro jogo
local METODOS = {
    comp = {
        nome = "componente da câmera",
        aplicar = function(pc, pcm, comp, v) if not comp then return false end; comp.FieldOfView = v; return true end,
        soltar  = function(pc, pcm, comp, base) if comp and base then pcall(function() comp.FieldOfView = base end) end end },
    compfn = {
        nome = "SetFieldOfView",
        aplicar = function(pc, pcm, comp, v) if not comp then return false end; comp:SetFieldOfView(v); return true end,
        soltar  = function(pc, pcm, comp, base) if comp and base then pcall(function() comp:SetFieldOfView(base) end) end end },
    locked = {
        nome = "LockedFOV",
        aplicar = function(pc, pcm, comp, v) pcm.LockedFOV = v; return true end,
        soltar  = function(pc, pcm, comp, base) pcall(function() pcm.LockedFOV = 0 end) end },
    orto = {
        nome = "câmera ortográfica",
        aplicar = function(pc, pcm, comp, v) if not comp then return false end; comp.OrthoWidth = v; return true end,
        soltar  = function(pc, pcm, comp, base) if comp and base then pcall(function() comp.OrthoWidth = base end) end end },
}
local ORDEM_PERSP = { "comp", "compfn", "locked" }

-- estado: "base" (lendo o zoom do jogo) -> "teste" (provando um método) -> "ok" ou "falhou"
cam.fase = "base"; cam.alvoNome = nil; cam.tent = 0; cam.tentIni = 0; cam.met = nil
cam.ortho = false; cam.aplicando = false; cam.soltouEm = -1; cam.real = nil; cam.testados = ""

local function soltarTudo(pc, pcm, comp)
    if cam.aplicando and cam.met and pcm then pcall(METODOS[cam.met].soltar, pc, pcm, comp, cam.base) end
    if cam.aplicando then cam.soltouEm = relogio() end
    cam.aplicando = false
end

local function aplicar(pc, pcm, comp, nomeMet, offGraus)
    local m = METODOS[nomeMet]
    local v
    if nomeMet == "orto" then v = cam.base * (1 + offGraus / 60) else v = cam.base + offGraus end
    local ok, r = pcall(m.aplicar, pc, pcm, comp, v)
    if ok and r then cam.aplicando = true; return true end
    return false
end

-- desvio do zoom (em graus de FOV) que a música pede agora
local function desvio(b)
    local t, off = b.t, 0
    if b.ativo then
        if b.vibe == 0 then off = math.sin(t * 0.9) * 1.6 * (0.5 + b.energia)                       -- CALMA: respira
        elseif b.vibe == 1 then off = -b.pulso * (2.2 + 2 * b.energia)                              -- DANÇANTE: pulsinho
        elseif b.vibe == 2 then off = -b.pulso * (4 + 5 * b.grave)                                  -- PESADA: soco no grave
        else off = -b.pulso * 2.5 + math.sin(t * 23) * 0.45 * (0.3 + b.energia) end                 -- AGITADA: pulso + tremor
    end
    if b.bebedeira > 0.3 then off = off + math.sin(t * 0.55) * (b.bebedeira - 0.3) * 6 end         -- cabeça pesada
    return off * b.forca
end

-- status da câmera pro painel (só escreve quando muda, ou 1x por segundo)
local function escreverStatus(s)
    if s == cam.ultStatus and cam.ticks - (cam.statusTick or 0) < 60 then return end
    cam.ultStatus = s; cam.statusTick = cam.ticks
    pcall(function() local f = io.open(CAMSTATUS, "w"); if f then f:write(s .. "\n"); f:close() end end)
end

-- ---------- LETRA NO MUNDO 3D: manda onde a câmera está e pra onde olha, todo quadro
-- %TEMP%\LyricShot_cam3d.txt:  seq;x;y;z;pitch;yaw;roll;fov;projecao;larguraOrto;#
local CAM3D = TEMP .. "\\LyricShot_cam3d.txt"
local pose = { seq = 0, avisou = false }
local function n3(v) return type(v) == "number" and v or 0 end
-- tenta várias fontes (cada jogo expõe a câmera de um jeito) e anota no log o que deu errado, uma vez só
local function xyz(loc) local x, y, z; pcall(function() x, y, z = loc.X, loc.Y, loc.Z end); if type(x) == "number" and type(y) == "number" and type(z) == "number" then return x, y, z end end
local function pyr(rot) local p, y, r; pcall(function() p, y, r = rot.Pitch, rot.Yaw, rot.Roll end); if type(p) == "number" and type(y) == "number" then return p, y, (type(r) == "number" and r or 0) end end
local FONTES_POSE = {
    { "cache do PlayerCameraManager", function(pcm) return pcm.CameraCachePrivate.POV end },
    { "GetCameraCacheView", function(pcm) return pcm:GetCameraCacheView() end },
    { "ViewTarget.POV", function(pcm) return pcm.ViewTarget.POV end },
}
local function enviarPose(pcm, pc)
    local x, y, z, p, yw, r, fov, modo, ow, fonte
    local diag = {}
    for _, fs in ipairs(FONTES_POSE) do
        local ok, v = pcall(fs[2], pcm)
        if ok and v ~= nil then
            local loc, rot
            pcall(function() loc = v.Location; rot = v.Rotation end)
            x, y, z = xyz(loc); p, yw, r = pyr(rot)
            if x and p then
                pcall(function() fov = num(v.FOV); modo = num(v.ProjectionMode); ow = num(v.OrthoWidth) end)
                fonte = fs[1]; break
            end
            table.insert(diag, fs[1] .. ": local=" .. type(loc) .. " rot=" .. type(rot))
        else table.insert(diag, fs[1] .. ": " .. tostring(v)) end
    end
    if not x then
        -- funções prontas da Unreal
        pcall(function() x, y, z = xyz(pcm:GetCameraLocation()); p, yw, r = pyr(pcm:GetCameraRotation()); fov = num(pcm:GetFOVAngle()) end)
        if x and p then fonte = "GetCameraLocation" else table.insert(diag, "GetCameraLocation falhou") end
    end
    if not x then
        -- o componente de câmera do personagem
        pcall(function() local c = camComp(pc); x, y, z = xyz(c:K2_GetComponentLocation()); p, yw, r = pyr(c:K2_GetComponentRotation()); fov = num(c.FieldOfView) end)
        if x and p then fonte = "componente da câmera" else table.insert(diag, "componente falhou") end
    end
    if not (x and p) then
        if not pose.diag then pose.diag = true; print("[LyricShot] letra 3D: não consegui ler a câmera (" .. table.concat(diag, " | ") .. ")\n") end
        return
    end
    pose.seq = pose.seq + 1
    local s = string.format("%d;%.2f;%.2f;%.2f;%.3f;%.3f;%.3f;%.2f;%d;%.2f;#\n", pose.seq, x, y, z, p, yw, r or 0, fov or 90, math.floor((modo or 0) + 0.5), ow or 0)
    local f = io.open(CAM3D, "w")
    if f then f:write(s); f:close() end
    if not pose.avisou then pose.avisou = true; print("[LyricShot] letra 3D: lendo a câmera por '" .. fonte .. "': " .. s) end
end
-- ---------- plano B da câmera: tremor de câmera (LegacyCameraShake) com zoom rapidinho a cada batida
local shake = { pronto = false, falhou = false, erro = nil, ultPulso = 0, ultEm = -9, batidas = 0, desvioMax = 0, medirAte = -1 }
local function prepararShake()
    if shake.pronto then return true end
    if shake.falhou then return false end
    for _, nome in ipairs({ "/Script/EngineCameras.LegacyCameraShake", "/Script/Engine.MatineeCameraShake" }) do
        local c = StaticFindObject(nome)
        if valid(c) then shake.classe = c; shake.cdo = StaticFindObject((nome:gsub("%.([^%.]+)$", ".Default__%1"))); break end
    end
    if not shake.classe or not valid(shake.cdo) then shake.falhou = true; shake.erro = "o jogo não tem o tremor de câmera"; return false end
    local ok, e = pcall(function()
        local cdo = shake.cdo
        cdo.OscillationDuration = 0.24; cdo.OscillationBlendInTime = 0.02; cdo.OscillationBlendOutTime = 0.10
        -- meia onda de seno: fecha o zoom e volta (o oscilador da Unreal faz sin(Frequency * tempo))
        cdo.FOVOscillation.Amplitude = -1; cdo.FOVOscillation.Frequency = 13; cdo.FOVOscillation.InitialOffset = 1
    end)
    if not ok then shake.falhou = true; shake.erro = "não consegui montar o tremor: " .. tostring(e); return false end
    shake.pronto = true
    print("[LyricShot] câmera: usando o tremor de câmera (" .. shake.classe:GetFullName() .. ")\n")
    return true
end

local function tremerNaBatida(pcm, b, agora)
    local fov = visaoReal(pcm)
    if not prepararShake() then
        escreverStatus("o jogo não deixou mexer no zoom nem no tremor de câmera (" .. tostring(shake.erro) .. ")")
        return
    end
    -- mede quanto o zoom de verdade mexeu logo depois de cada batida (pra saber se funcionou)
    if fov and cam.base and agora < shake.medirAte then shake.desvioMax = math.max(shake.desvioMax, math.abs(fov - cam.base)) end
    if fov and agora > shake.medirAte + 0.5 then cam.base = fov end
    if shake.batidas >= 6 and shake.desvioMax < 0.2 then return end   -- não funciona neste jogo: o overlay pulsa a tela
    local p = b.pulso or 0
    local bateu = p > 0.75 and shake.ultPulso < 0.5 and agora - shake.ultEm > 0.16
    shake.ultPulso = p
    if bateu and b.ativo then
        local forca
        if b.vibe == 2 then forca = 4 + 5 * b.grave            -- PESADA: soco forte no grave
        elseif b.vibe == 1 then forca = 2.2 + 2 * b.energia    -- DANÇANTE: pulsinho
        elseif b.vibe == 3 then forca = 2.5                    -- AGITADA
        else forca = 0 end                                     -- CALMA: sem soco
        forca = forca * b.forca
        if forca > 0.1 then
            local ok, e = pcall(function() pcm:StartCameraShake(shake.classe, forca, 0, { Pitch = 0, Yaw = 0, Roll = 0 }) end)
            if not ok then ok, e = pcall(function() pcm:StartCameraShake(shake.classe, forca) end) end
            if ok then shake.batidas = shake.batidas + 1; shake.ultEm = agora; shake.medirAte = agora + 0.3
            elseif shake.erro ~= tostring(e) then shake.erro = tostring(e); print("[LyricShot] câmera: tremor deu erro: " .. shake.erro .. "\n") end
        end
    end
    if shake.batidas >= 6 and shake.desvioMax < 0.2 then
        escreverStatus(string.format("o tremor de câmera foi enviado %d vezes mas o zoom não mexeu (FOV %s)", shake.batidas, fov and string.format("%.0f°", fov) or "?"))
    else
        escreverStatus(string.format("pulsando com o tremor de câmera · %d batidas · zoom mexeu até %.1f°", shake.batidas, shake.desvioMax))
    end
end

local function camTick()
    cam.ticks = cam.ticks + 1
    local agora = relogio()
    local b = lerBatida()
    local pc, pcm = pcmAtual()
    if pcm then local okp, ep = pcall(enviarPose, pcm, pc); if not okp and not pose.erro then pose.erro = true; print("[LyricShot] letra 3D: erro " .. tostring(ep) .. "\n") end end
    if b and b.seq ~= cam.lastSeq then cam.lastSeq = b.seq; cam.lastSeqAt = agora end
    local vivo = b ~= nil and (agora - cam.lastSeqAt) < 1.0 and b.forca > 0
    if not pcm then escreverStatus("jogo aberto, câmera ainda não disponível"); return end
    local comp, vt = camComp(pc)

    -- trocou de câmera (outra cena): mede tudo de novo
    local nomeVt = nil
    pcall(function() nomeVt = vt:GetFullName() end)
    if nomeVt ~= cam.alvoNome then
        soltarTudo(pc, pcm, comp)
        cam.alvoNome = nomeVt; cam.fase = "base"; cam.tent = 0; cam.met = nil; cam.testados = ""
    end

    if not vivo then
        soltarTudo(pc, pcm, comp)
        if cam.fase == "ok" then escreverStatus(string.format("pronta · %s · FOV do jogo %.0f° (música parada ou efeito desligado)", METODOS[cam.met].nome, cam.base or 0)) end
        return
    end

    -- depois de soltar, espera uns quadros pra câmera voltar ao normal antes de medir
    if not cam.aplicando and agora - cam.soltouEm < 0.08 then return end

    if cam.fase == "base" then
        local fov, modo, ow = visaoReal(pcm)
        if not fov then escreverStatus("não consegui ler a câmera do jogo"); return end
        cam.ortho = modo == 1
        cam.base = cam.ortho and (ow or (comp and num(comp.OrthoWidth)) or 0) or fov
        if cam.base <= 0 then escreverStatus("câmera sem medida válida"); return end
        cam.fase = "teste"; cam.tent = 0
        return
    end

    if cam.fase == "teste" then
        local ordem = cam.ortho and { "orto" } or ORDEM_PERSP
        if cam.tent == 0 then cam.tent = 1; cam.tentIni = agora; cam.met = ordem[1] end
        local quer = -8   -- prova: fecha 8° (ou ~13% na ortográfica) por um instante
        if not aplicar(pc, pcm, comp, cam.met, quer) then cam.tentIni = agora - 99 end
        local fov, _, ow = visaoReal(pcm)
        local real = cam.ortho and ow or fov
        local alvo = cam.ortho and cam.base * (1 + quer / 60) or cam.base + quer
        local funcionou = real and math.abs(real - alvo) < (cam.ortho and math.abs(alvo) * 0.03 or 1.0)
        if funcionou then
            cam.fase = "ok"; soltarTudo(pc, pcm, comp); cam.rebaseAt = agora + 2
            print(string.format("[LyricShot] câmera: método '%s' funciona (base %.1f, medido %.1f)\n", cam.met, cam.base, real))
            return
        end
        if agora - cam.tentIni > 0.35 then
            soltarTudo(pc, pcm, comp)
            cam.testados = cam.testados .. (cam.testados == "" and "" or ", ") .. METODOS[cam.met].nome
            cam.tent = cam.tent + 1
            if cam.tent > #ordem then
                cam.fase = "falhou"
                print("[LyricShot] câmera: nenhum método mexeu no zoom (" .. cam.testados .. ")\n")
            else cam.met = ordem[cam.tent]; cam.tentIni = agora end
        end
        return
    end

    if cam.fase == "falhou" then
        -- plano B: o zoom direto não funciona, então dá um "soco" na câmera a cada batida com o tremor de câmera
        -- da própria Unreal (o jogo aplica o tremor por cima da câmera dele)
        tremerNaBatida(pcm, b, agora)
        return
    end

    -- fase "ok": dança. A cada 2 s devolve a câmera por um instante pra reler o zoom do jogo.
    if cam.aplicando and agora >= cam.rebaseAt then soltarTudo(pc, pcm, comp); cam.relendo = true; return end
    if not cam.aplicando and not cam.relendo and agora >= cam.rebaseAt then cam.relendo = true end
    if cam.relendo then
        local fov, _, ow = visaoReal(pcm)
        local v = cam.ortho and ow or fov
        if v and v > 0 then cam.base = v end
        cam.relendo = false; cam.rebaseAt = agora + 2
    end
    local off = desvio(b)
    if math.abs(off) < 0.05 then soltarTudo(pc, pcm, comp)
    else aplicar(pc, pcm, comp, cam.met, off) end
    local fov = visaoReal(pcm)
    escreverStatus(string.format("dançando · %s · FOV do jogo %.0f° · agora %.1f°", METODOS[cam.met].nome, cam.base or 0, fov or 0))
end

-- roda direto na thread do jogo, 1x por quadro (sem LoopAsync: duas threads no mesmo Lua dão erro)
local function camLoop()
    local ok, err = pcall(camTick)
    if not ok and cam.erro ~= tostring(err) then
        cam.erro = tostring(err)
        print("[LyricShot] câmera: " .. cam.erro .. "\n")
    end
    return false
end
if LoopInGameThreadAfterFrames then LoopInGameThreadAfterFrames(1, camLoop)
else LoopAsync(16, function() ExecuteInGameThread(camLoop); return false end) end

local function resolve(path)
    local roots = getRoots()
    local cur = nil
    local first = true
    for seg in path:gmatch("[^%.]+") do
        if first then cur = roots[seg]; first = false
        else
            if not valid(cur) then return nil end
            cur = read(cur, seg)
        end
        if cur == nil then return nil end
    end
    return cur
end

local function normalize(v)
    if type(v) == "boolean" then return v and 1 or 0 end
    if type(v) ~= "number" then return nil end
    local d
    if MAXIMO > 0 then d = v / MAXIMO elseif v <= 1 then d = v else d = v / 100 end
    if d < 0 then d = 0 elseif d > 1 then d = 1 end
    return d, v
end

if CAMINHO ~= "" then
    -- além da porcentagem, manda o estado do bebedor pra detectar vômito:
    --   bebedeira;bruto;busted;alcoolAtual;alcoolMax;totalConsumido
    -- e anota em LyricShot_eventos.txt toda vez que alguma variável do DrinkerStatus muda (pra estudar o jogo)
    local EVENTOS = TEMP .. "\\LyricShot_eventos.txt"
    local ultimoStatus = {}
    local ultimaLinha = nil
    local nomesStatus = nil
    local function registrar(ds)
        if nomesStatus == nil then
            nomesStatus = {}
            pcall(function() forEachProp(ds, function(n, tp) if NUMERIC[tp] then table.insert(nomesStatus, n) end end) end)
        end
        local mudou = {}
        for _, n in ipairs(nomesStatus) do
            if n ~= "AlcoholCurrentPercent" then
                local v = read(ds, n)
                if v ~= nil and ultimoStatus[n] ~= nil and ultimoStatus[n] ~= v then
                    table.insert(mudou, n .. " " .. fmt(ultimoStatus[n]) .. " -> " .. fmt(v))
                end
                ultimoStatus[n] = v
            end
        end
        if #mudou > 0 then
            local f = io.open(EVENTOS, "a")
            if f then f:write(os.date("%H:%M:%S") .. "  " .. table.concat(mudou, "  |  ") .. "\n"); f:close() end
        end
    end
    pcall(function() local f = io.open(EVENTOS, "w"); if f then f:write("LyricShot - eventos do bebedor (" .. os.date("%d/%m %H:%M") .. ")\n"); f:close() end end)

    local function enviar()
        pcall(function()
            local d, raw = normalize(resolve(CAMINHO))
            if d == nil then
                -- personagem ainda não existe (menu/troca de cena): repete a última linha pra mostrar que o jogo segue vivo
                if ultimaLinha then local f = io.open(SAIDA, "w"); if f then f:write(ultimaLinha); f:close() end end
                return
            end
            local busted, cur, mx, tot = 0, -1, -1, -1
            local ds = resolve("pawn.DrinkerStatus")
            if valid(ds) then
                busted = read(ds, "bBusted") == true and 1 or 0
                cur = num(read(ds, "AlcoholCurrent")) or -1
                mx  = num(read(ds, "AlcoholMax")) or -1
                tot = num(read(ds, "TotalAlcoholConsumed")) or -1
                pcall(registrar, ds)
            end
            -- %.3f e não %d: o álcool pode vir quebrado (3.5) e o %d do Lua 5.4 dá erro com número não inteiro;
            -- aí a linha não era gravada e o overlay achava que o jogo tinha desconectado
            ultimaLinha = string.format("%.4f;%s;%d;%.3f;%.3f;%.3f\n", d, fmt(raw), busted, cur, mx, tot)
            local f = io.open(SAIDA, "w")
            if f then f:write(ultimaLinha); f:close() end
        end)
        return false
    end
    -- conta por QUADROS e não pelo relógio do jogo: o relógio do jogo para nos menus/pausas e o overlay achava que o jogo tinha desconectado
    if LoopInGameThreadAfterFrames then LoopInGameThreadAfterFrames(8, enviar)
    else LoopAsync(150, function() ExecuteInGameThread(enviar); return false end) end
    print("[LyricShot] enviando '" .. CAMINHO .. "' para o overlay em " .. SAIDA .. "\n")
else
    print("[LyricShot] modo descoberta: F7 antes e depois de um shot, depois veja " .. DESC .. "\n")
end

-- ===================== VOLUME SEPARADO: MÚSICA DO JOGO, VOZ, EFEITOS =====================
-- O painel escreve %TEMP%\LyricShot_volume.txt (seq;musica;voz;efeitos, de 0 a 1) e aqui a gente muda o volume
-- dos canais de som do próprio jogo (SC_BGM, SC_Voice, SC_SE). O volume original de cada canal é guardado e
-- multiplicado, então 100% = exatamente como o jogo vem.
local VOLFILE = TEMP .. "\\LyricShot_volume.txt"
local SOMSTATUS = TEMP .. "\\LyricShot_som.txt"
local CANAIS = { { nome = "SC_BGM", campo = 2, rotulo = "música" }, { nome = "SC_Voice", campo = 3, rotulo = "voz" }, { nome = "SC_SE", campo = 4, rotulo = "efeitos" } }
local som = { orig = {}, cls = {}, aplicado = {}, buscaEm = -99, ticks = 0, erro = nil }

local function lerVolume()
    local f = io.open(VOLFILE, "r")
    if not f then return nil end
    local s = f:read("*l"); f:close()
    if not s then return nil end
    local v = {}
    for x in s:gmatch("[^;]+") do v[#v + 1] = tonumber(x) end
    if #v < 4 then return nil end
    return v
end

local function acharCanais()
    local todos = nil
    pcall(function() todos = FindAllOf("SoundClass") end)
    if not todos then return end
    for _, c in ipairs(todos) do
        local n = nil
        pcall(function() n = c:GetFName():ToString() end)
        for _, k in ipairs(CANAIS) do
            if n == k.nome and not valid(som.cls[k.nome]) then som.cls[k.nome] = c; som.aplicado[k.nome] = nil end
        end
    end
end

local function somTick()
    som.ticks = som.ticks + 1
    local v = lerVolume()
    if not v then return false end                -- nunca mexeu no painel: deixa o jogo como está
    local falta = false
    for _, k in ipairs(CANAIS) do if not valid(som.cls[k.nome]) then falta = true end end
    if falta and som.ticks - som.buscaEm > 120 then som.buscaEm = som.ticks; pcall(acharCanais) end
    local partes = {}
    for _, k in ipairs(CANAIS) do
        local c = som.cls[k.nome]
        local alvo = v[k.campo]
        if valid(c) and alvo then
            if som.orig[k.nome] == nil then pcall(function() som.orig[k.nome] = c.Properties.Volume end) end
            local o = som.orig[k.nome] or 1
            if som.aplicado[k.nome] ~= alvo then
                local ok, e = pcall(function() c.Properties.Volume = o * alvo end)
                if ok then som.aplicado[k.nome] = alvo
                elseif som.erro ~= tostring(e) then som.erro = tostring(e); print("[LyricShot] som: " .. som.erro .. "\n") end
            end
            table.insert(partes, string.format("%s %d%%", k.rotulo, math.floor(alvo * 100 + 0.5)))
        else
            table.insert(partes, k.rotulo .. " (canal não encontrado ainda)")
        end
    end
    if som.ticks % 60 == 0 or som.ticks < 3 then
        pcall(function() local f = io.open(SOMSTATUS, "w"); if f then f:write(table.concat(partes, " · ") .. "\n"); f:close() end end)
    end
    return false
end
local function somLoop() local ok, e = pcall(somTick); if not ok and som.erro ~= tostring(e) then som.erro = tostring(e); print("[LyricShot] som: " .. som.erro .. "\n") end; return false end
if LoopInGameThreadAfterFrames then LoopInGameThreadAfterFrames(15, somLoop) end

-- ===================== SAIR DO JOGO =====================
-- Quando o botão "Sair" do jogo chama QuitGame, avisa o overlay pra mostrar o Resumo da noitada na hora,
-- antes de o jogo terminar de fechar (se fechar de outro jeito, o overlay percebe e mostra logo depois).
local function avisarSaida()
    pcall(function() local f = io.open(CMD, "w"); if f then f:write("resumo\n"); f:close() end end)
end
for _, fn in ipairs({ "/Script/Engine.KismetSystemLibrary:QuitGame" }) do
    local ok, err = pcall(RegisterHook, fn, function() avisarSaida() end)
    print("[LyricShot] gancho de saída " .. fn .. ": " .. (ok and "ok" or tostring(err)) .. "\n")
end