-- =====================================================================
--  Dofus Focus pour Mac (Hammerspoon)
--  Passe d'un compte Dofus a l'autre. N'envoie aucune touche ni aucun clic
--  au jeu et ne le lit pas : il met seulement une fenetre au premier plan.
-- =====================================================================
local M = {}

-- Raccourcis : modifie ces lignes si besoin, puis « Reload Config ».
local MODS = { "ctrl" }                                  -- ex. { "alt" } ou { "ctrl", "alt" }
-- Touches 1 a 8 par leur position : marche en AZERTY comme en QWERTY.
local CHIFFRES = { 18, 19, 20, 21, 23, 22, 26, 28 }
local ESPACE, TAB = 49, 48

local ATTENTE = "Connexion…"
local ordre = hs.settings.get("dofusfocus.ordre") or {}  -- pseudos, dans l'ordre choisi
local noms = {}                                          -- dernier pseudo connu par processus
local dernier = nil                                      -- dernier personnage affiche

local function rang(nom)
  for i, n in ipairs(ordre) do if n == nom then return i end end
end

-- Titre Dofus : "Pseudo - Classe - Version - Release"
local function lireTitre(titre)
  local parts = {}
  for p in ((titre or "") .. " - "):gmatch("(.-) %- ") do parts[#parts + 1] = p end
  if #parts >= 4 and parts[1] ~= "" then return parts[1], parts[2] end
end

local function estDofus(app)
  local nom = (app:name() or ""):lower()
  local id = (app:bundleID() or ""):lower()
  return app:kind() == 1 and (nom:find("dofus", 1, true) or id:find("dofus", 1, true)) ~= nil
end

-- Un element par personnage. Sans fenetre visible (autre bureau, plein ecran),
-- on garde l'application elle-meme : l'activer suffit a changer de bureau.
local function lister()
  local liste, change, vivants = {}, false, {}
  for _, app in ipairs(hs.application.runningApplications()) do
    if estDofus(app) then
      local pid, fenetres = app:pid(), {}
      vivants[pid] = true
      for _, w in ipairs(app:allWindows()) do
        if (w:title() or "") ~= "" then fenetres[#fenetres + 1] = w end
      end
      if #fenetres == 0 then fenetres[1] = false end
      for _, w in ipairs(fenetres) do
        local nom, classe
        if w then nom, classe = lireTitre(w:title()) end
        if nom and #fenetres == 1 then noms[pid] = { nom, classe } end
        if not w and noms[pid] then nom, classe = noms[pid][1], noms[pid][2] end
        if nom and not rang(nom) then ordre[#ordre + 1] = nom; change = true end
        liste[#liste + 1] = {
          app = app, win = w or nil, nom = nom or ATTENTE, classe = classe, pid = pid,
          id = w and w:id() or 0, tri = nom and rang(nom) or 10000,
        }
      end
    end
  end
  for pid in pairs(noms) do if not vivants[pid] then noms[pid] = nil end end
  if change then hs.settings.set("dofusfocus.ordre", ordre) end
  table.sort(liste, function(a, b)
    if a.tri ~= b.tri then return a.tri < b.tri end
    if a.pid ~= b.pid then return a.pid < b.pid end
    return a.id < b.id
  end)
  return liste
end

local function cle(e) return e.pid .. ":" .. e.id end

local function actuel(liste)
  local app = hs.application.frontmostApplication()
  local pid = app and app:pid()
  local w = hs.window.focusedWindow()
  local wid = w and w:id()
  local parApp
  for i, e in ipairs(liste) do
    if e.pid == pid then
      if e.id == wid then return i end
      parApp = parApp or i
    end
  end
  return parApp
end

local function afficher(e)
  if not e then return end
  dernier = cle(e)
  if e.app:isHidden() then e.app:unhide() end
  if e.win then
    if e.win:isMinimized() then e.win:unminimize() end
    e.win:focus()
  else
    e.app:activate()
  end
end

local function aller(i) afficher(lister()[i]) end

local function pas(sens)
  local liste = lister()
  if #liste == 0 then hs.alert.show("Aucun Dofus ouvert"); return end
  local i = actuel(liste)
  if not i then for k, e in ipairs(liste) do if cle(e) == dernier then i = k end end end
  afficher(liste[i and ((i - 1 + sens) % #liste) + 1 or 1])
end

local function deplacer(a, b)
  local i, j = rang(a), rang(b)
  if i and j then
    ordre[i], ordre[j] = ordre[j], ordre[i]
    hs.settings.set("dofusfocus.ordre", ordre)
  end
end

-- ---------------------------------------------------------------- raccourcis
local refus = {}
local function lier(mods, touche, nom, action)
  if hs.hotkey.assignable(mods, touche) and not hs.hotkey.systemAssigned(mods, touche) then
    M.touches[#M.touches + 1] = hs.hotkey.bind(mods, touche, action)
    return true
  end
  if nom then refus[#refus + 1] = nom end
  return false
end

M.touches = {}
local nomMods = table.concat(MODS, "+"):gsub("ctrl", "Ctrl"):gsub("alt", "Option"):gsub("cmd", "Cmd"):gsub("shift", "Maj")
for i, code in ipairs(CHIFFRES) do
  lier(MODS, code, nomMods .. "+" .. i, function() aller(i) end)
end
local modsMaj = { "shift" }
for _, m in ipairs(MODS) do modsMaj[#modsMaj + 1] = m end
-- Ctrl+Espace sert parfois a changer de clavier sur Mac : dans ce cas, Tab le remplace.
local function lierDefilement(mods, prefixe, sens)
  if lier(mods, ESPACE, nil, function() pas(sens) end) then return prefixe .. "Espace" end
  if lier(mods, TAB, prefixe .. "Tab", function() pas(sens) end) then return prefixe .. "Tab" end
  return "aucun raccourci"
end
local suivant = lierDefilement(MODS, nomMods .. "+", 1)
local precedent = lierDefilement(modsMaj, nomMods .. "+Maj+", -1)

-- ---------------------------------------------------------------- menu
local function menu()
  local liste, items, ranger = lister(), {}, {}
  local ici = actuel(liste)
  if #liste == 0 then items[1] = { title = "Aucun Dofus ouvert", disabled = true } end
  for i, e in ipairs(liste) do
    items[#items + 1] = {
      title = i .. ". " .. e.nom .. (e.classe and " (" .. e.classe .. ")" or ""),
      checked = i == ici, fn = function() afficher(e) end,
    }
    local avant = liste[i - 1]
    if avant and e.nom ~= ATTENTE and avant.nom ~= ATTENTE then
      ranger[#ranger + 1] = { title = "Monter " .. e.nom, fn = function() deplacer(e.nom, avant.nom) end }
    end
  end
  items[#items + 1] = { title = "-" }
  if #ranger > 0 then items[#items + 1] = { title = "Changer l'ordre", menu = ranger } end
  items[#items + 1] = { title = "Suivant : " .. suivant, fn = function() pas(1) end }
  items[#items + 1] = { title = "Précédent : " .. precedent, fn = function() pas(-1) end }
  if #refus > 0 then items[#items + 1] = { title = "Déjà pris par le Mac : " .. table.concat(refus, ", "), disabled = true } end
  if not hs.accessibilityState() then
    items[#items + 1] = { title = "⚠️ Autoriser Hammerspoon (Accessibilité)…", fn = function() hs.accessibilityState(true) end }
  end
  return items
end

M.barre = hs.menubar.new()
if M.barre then M.barre:setTitle("Dofus"); M.barre:setMenu(menu) end
if not hs.accessibilityState() then hs.accessibilityState(true) end
hs.alert.show("Dofus Focus est prêt")

return M
