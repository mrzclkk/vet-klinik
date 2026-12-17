// Kaydırma ve fare hareketleri: ana sayfa, Hakkımızda ve evcil hayvan ayrıntısı kullanır.
// Hazır kütüphane yok; her bölüm, ilgili öğe sayfada varsa çalışır.
(function () {
    const kunye = document.getElementById("kunye");
    const girdi = document.getElementById("dostAdi");
    const soz = document.getElementById("soz");
    const sahneAlt = document.getElementById("sahneAlt");
    const katmanlar = [...document.querySelectorAll("[data-hiz]")];
    const sinirla = (sayi, enAz, enCok) => Math.min(enCok, Math.max(enAz, sayi));

    // 1) Yazılan ad künyeye işlenir; uzun adlarda yazı küçülür
    if (girdi) {
        const ad = document.getElementById("kunyeAdi");
        girdi.addEventListener("input", function () {
            ad.textContent = girdi.value.trim() || girdi.placeholder;
            ad.style.fontSize = Math.min(46, 330 / ad.textContent.length) + "px";
        });
    }

    // Cihazında hareketi azaltan kullanıcıda sayfa sabit kalır
    if (matchMedia("(prefers-reduced-motion: reduce)").matches) return;

    // 2) Künye fareye doğru döner: farenin künyeye uzaklığı açıya çevrilir
    if (kunye) {
        const alan = document.getElementById("kunyeAlani");
        alan.addEventListener("pointermove", function (e) {
            const a = alan.getBoundingClientRect();
            const k = kunye.parentElement.getBoundingClientRect();
            kunye.classList.add("takip");
            kunye.style.setProperty("--yatay", (e.clientX - k.left - k.width / 2) / a.width * 90 + "deg");
            kunye.style.setProperty("--dikey", (k.top + k.height / 2 - e.clientY) / a.height * 50 + "deg");
        });
        alan.addEventListener("pointerleave", () => kunye.classList.remove("takip"));
    }

    // 3) Cümle kelimelere ayrılır; kaydırdıkça sırayla koyulaşır
    const kelimeler = (soz?.textContent.trim().split(/\s+/) ?? []).map(function (kelime) {
        const parca = document.createElement("span");
        parca.textContent = kelime;
        return parca;
    });
    soz?.replaceChildren(...kelimeler.flatMap(k => [k, " "]));

    function ciz() {
        const ekran = innerHeight;

        // 4) Her katman, bulunduğu bölümün ekran ortasına uzaklığı x kendi hızı kadar kayar
        const yerler = katmanlar.map(k => k.parentElement.getBoundingClientRect());
        katmanlar.forEach(function (katman, i) {
            const uzaklik = yerler[i].top + yerler[i].height / 2 - ekran / 2;
            if (Math.abs(uzaklik) < ekran * 1.5) katman.style.translate = "0 " + (uzaklik * katman.dataset.hiz).toFixed(1) + "px";
        });

        // Başlık aşağı inerken altındaki yazının üstüne binmesin diye yazı solar
        if (sahneAlt) sahneAlt.style.opacity = sinirla(1 - scrollY / (ekran * .35), 0, 1);

        if (soz) {
            const s = soz.getBoundingClientRect();
            const ilerleme = (ekran * .9 - s.top) / (ekran * .35 + s.height);
            kelimeler.forEach((k, i) => k.style.opacity = sinirla(ilerleme * kelimeler.length - i, .18, 1));
        }

        // 5) Ana sayfada künye ekrana girerken bir tur döner, ortaya gelince önü görünür
        if (girdi) {
            const a = kunye.parentElement.getBoundingClientRect();
            const kalan = sinirla((a.top + a.height / 2 - ekran * .6) / (ekran * .5), 0, 1);
            kunye.style.setProperty("--tur", (kalan * 360).toFixed(1) + "deg");
        }
    }

    // Kaydırma olayı çok sık gelir; ekran her yenilendiğinde en fazla bir kez çizilir
    let bekliyor = false;
    function cizimIste() {
        if (bekliyor) return;
        bekliyor = true;
        requestAnimationFrame(function () { bekliyor = false; ciz(); });
    }
    addEventListener("scroll", cizimIste, { passive: true });
    addEventListener("resize", cizimIste);
    ciz();
})();
