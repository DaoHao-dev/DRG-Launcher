-- DRG To Sau / Steam / UE4SS 3.x
-- Opt-in at the Space Rig, before hosting a friends-only mission.
local helpers = require("UEHelpers")
local slots = 6
local previous = nil
local function log(msg)
    print("[DRGToSau] " .. msg .. "\n")
end

local function apply(restore)
    local pc = helpers.GetPlayerController()
    if not pc or not pc:IsValid() or not pc:HasAuthority() then
        log("Chi chu phong moi doi duoc gioi han.")
        return
    end
    local gi = FindFirstOf("BP_GameInstance_C")
    if not gi or not gi:IsValid() then
        gi = FindFirstOf("FSDGameInstance")
    end
    if not gi or not gi:IsValid() then
        log("Hay doi den khi vao tram khong gian.")
        return
    end
    local current = gi:GetOverrideMaxPlayerCount()
    if type(current) ~= "number" then
        log("Khong doc duoc gioi han. Chua thay doi.")
        return
    end
    if restore and previous == nil then
        log("Chua co thay doi de khoi phuc.")
        return
    end
    if previous ~= nil and current ~= slots and current ~= previous then
        log("Gioi han da doi boi nguon khac. Khong ghi de.")
        return
    end
    local target = restore and previous or slots
    if not restore and previous == nil then previous = current end
    gi:SetOverrideMaxPlayerCount(target)
    local actual = gi:GetOverrideMaxPlayerCount()
    if actual ~= target then
        log("Game chua nhan gioi han. Kiem tra lai phong.")
        return
    end
    if restore then previous = nil end
    log("Override = " .. tostring(actual) .. ". Tao lai phong rieng neu can.")
end
local function request(restore)
    ExecuteInGameThread(function()
        local ok, err = pcall(apply, restore)
        if not ok then log("Loi API: " .. tostring(err)) end
    end)
end
RegisterKeyBind(Key.F6, {ModifierKey.CONTROL}, function() request(false) end)
RegisterKeyBind(Key.F6, {ModifierKey.SHIFT}, function() request(true) end)
log("Ctrl+F6: 6 nguoi. Shift+F6: khoi phuc.")
