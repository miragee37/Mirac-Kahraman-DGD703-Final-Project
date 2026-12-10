// [M3] Sis + sis düdüğü + sis dalgası metinleri (ART_BIBLE: kuru espri, talimatlar düz emir kipi; telgraflar STOP'lu).
namespace Fener.Core
{
    public static partial class Loc
    {
        static void FillM3Fog()
        {
            // ---- telgraflar
            A("fog.tg.start", "SİS BASTI STOP GEMİ GEÇERKEN SİS DÜDÜĞÜ ÇALINMALI STOP DÜDÜK FENER DÜZLÜĞÜNDE STOP", "FOG ROLLING IN STOP SOUND THE FOG HORN WHILE THE SHIP PASSES STOP HORN IS ON THE LIGHTHOUSE PLATEAU STOP");
            A("fog.tg.ship", "SİS VAR STOP GEMİ GEÇERKEN SİS DÜDÜĞÜNÜ ÇALIN STOP", "FOG ON THE WATER STOP SOUND THE FOG HORN AS THE SHIP PASSES STOP");
            A("fog.tg.wave", "DENİZDEN SİS SETİ GELİYOR STOP GÖRÜŞ SIFIRA İNECEK STOP IŞIKTAN AYRILMAYIN STOP", "FOG BANK COMING IN FROM THE SEA STOP VISIBILITY WILL DROP TO NOTHING STOP STAY NEAR THE LIGHT STOP");
            A("fog.tg.waveSmall", "DENİZDEN SİS GELİYOR STOP KISA SÜRER STOP IŞIKTAN AYRILMAYIN STOP", "FOG COMING IN FROM THE SEA STOP IT WILL NOT LAST STOP STAY NEAR THE LIGHT STOP");
            // ---- bildirimler
            A("fog.toast.start", "Sis bastı. Gemi geçerken sis düdüğü çalınacak.", "Fog's in. Someone sounds the fog horn when the ship passes.");
            A("fog.toast.ship", "Sis var! Gemi geçerken sis düdüğünü çalın.", "Fog! Sound the fog horn while the ship passes.");
            A("fog.toast.silent", "Gemi sisin içinde! Sis düdüğünü çalın!", "The ship is in the fog! Sound the fog horn!");
            A("fog.toast.wave", "Sis seti geliyor. Yanında hortlak da getirir.", "A fog bank is rolling in. It brings company.");
            A("fog.toast.waveGone", "Sis seti çekildi. Misafirler de gitti.", "The fog bank has lifted. So have the guests.");
            // ---- düdük
            A("fog.horn.prompt", "[E basılı tut] Sis düdüğünü çevir", "[Hold E] Crank the fog horn");
            A("fog.horn.promptFog", "[E basılı tut] Sis düdüğünü çevir (gemi geçerken)", "[Hold E] Crank the fog horn (while the ship passes)");
            A("fog.horn.cranking", "[E basılı tut] Düdük çalıyor. Çevirmeye devam", "[Hold E] Horn sounding. Keep cranking");
            // ---- hedefler
            A("obj.fogNight", "Sisli gece. Gemi geçerken sis düdüğü çalınacak.", "Foggy night. The fog horn sounds when the ship passes.");
            A("obj.fogHorn", "Sis var: gemi geçerken sis düdüğünü çalın.", "Fog: sound the fog horn while the ship passes.");
            A("obj.fogHornOn", "Sis düdüğü çalıyor. Gemi geçene dek sürdürün.", "Fog horn sounding. Keep it up until the ship is past.");
            A("obj.fogWave", "Sis seti adada. Işığın yanında kalın.", "Fog bank over the island. Stay near the light.");
        }
    }
}
