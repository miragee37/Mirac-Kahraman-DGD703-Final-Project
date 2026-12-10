// [v0.15.4] El arabası sürüşü (sapa bağlan, W/S/A/D) + kızak binicisi sürüşü metinleri (Gameplay/HandCart.cs, Gameplay/Sled.cs, UI/HudController).
// Yeni anahtarlar, eskileri ezmez.
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillCart0154()
        {
            A("cart.latch", "[E] Sapa geç ve sür", "[E] Take the handle and drive");
            A("cart.latchDuo", "[E] İkinci sapa geç (iki kişi daha hızlı)", "[E] Take the second handle (two go faster)");
            A("cart.drive", "[W/S] Sür · [A/D] Dön · [E] Bırak", "[W/S] Drive · [A/D] Steer · [E] Let go");
            A("sled.rideDocked", "[W] Ayakla it, kay! · [E]/[Boşluk] İn", "[W] Kick off and slide! · [E]/[Space] Get out");
            A("sled.rideSlide", "[W] İt · [S] Fren · [A/D] Virajın içine yaslan · [Boşluk] Atla", "[W] Push · [S] Brake · [A/D] Lean into the bend · [Space] Jump off");
        }
    }
}
