-- Run with the VISE 0.6.2 SDK, outside the game. The simulated phone is closed.
local T = require("vise_test")

T.test("Garage Lens loads and stays idle with a closed phone", function()
    T.wait(600)
    T.logged("Garage Lens: native phone reader ready")
    T.equal(T.log_count("Garage Lens: phone events unavailable"), 0)
    T.equal(#T.calls("UIEVENTS::EVENTS_UI_PEEK_MESSAGE", "u32,buf"), 0)
end)
