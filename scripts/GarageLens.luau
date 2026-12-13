-- Read-only VISE companion. Never opens a phone, selects a row or consumes input.
-- An open phone alone cannot start a preview. The ASI recognizes Scooter Bros.
local phone = vise.gameui and vise.gameui.phone
if not (phone and phone.is_open and vise.events and vise.events.emit) then return end
local last = false
local elapsed = 1
local back = vise.joaat("INPUT_CELLPHONE_CANCEL")
local accept = vise.joaat("INPUT_CELLPHONE_SELECT")
local held = false
local function pressed(action)
    local ok, down = pcall(vise.native.call, "PAD::IS_CONTROL_PRESSED", "i32,u32->b", 0, action)
    return ok and down == true
end
vise.on_tick(function(dt)
    local open = phone.is_open()
    elapsed += dt
    local key = open and (pressed(back) or pressed(accept))
    if key and not held then
        vise.events.emit("GarageLens:leave")
    end
    held = key
    if open ~= last or (open and elapsed >= 0.20) then
        vise.events.emit(if open then "GarageLens:open" else "GarageLens:closed")
        elapsed = 0
    end
    last = open
end)
