$(function () {
    const $mesajlar = $("#sohbetMesajlar");
    const $girdi = $("#sohbetGirdi");
    const $gonder = $("#sohbetFormu button");
    const $oneriler = $("#sohbetOneriler");

    // sessionStorage sayfa değişince korunur, sekme kapanınca tarayıcı tarafından silinir.
    // Kayıt türleri: kullanici, asistan (metin) · oneri (onay bekleyen randevu) · hayvanEkle · liste
    const ANAHTAR = "sohbet-" + $mesajlar.data("kullanici");
    let kayitlar = JSON.parse(sessionStorage.getItem(ANAHTAR) ?? "[]");

    function kaydet() {
        sessionStorage.setItem(ANAHTAR, JSON.stringify(kayitlar));
    }

    function ekle(kayit) {
        kayitlar.push(kayit);
        kaydet();
        goster(kayit);
    }

    function goster(kayit) {
        if (kayit.tur === "oneri") oneriGoster(kayit);
        else if (kayit.tur === "hayvanEkle") hayvanEkleGoster();
        else if (kayit.tur === "liste") listeGoster(kayit);
        else balonEkle(kayit.metin, "vk-balon-" + kayit.tur);
    }

    function sonaKaydir() {
        $mesajlar.scrollTop($mesajlar[0].scrollHeight);
    }

    // Metin .text() ile eklenir; modelden gelen içerik HTML olarak yorumlanmaz
    function balonEkle(metin, sinif) {
        const $balon = $("<div>").addClass("vk-balon " + sinif).text(metin).appendTo($mesajlar);
        sonaKaydir();
        return $balon;
    }

    function hayvanEkleGoster() {
        $("<a class='btn btn-sm btn-primary align-self-start'>Evcil hayvan ekle</a>")
            .attr("href", $mesajlar.data("hayvan-ekle"))
            .appendTo($mesajlar);
        sonaKaydir();
    }

    // Yönetim asistanının bulduğu kayıtlar; veritabanından gelir, modelin yazdığı metin değildir
    function listeGoster(liste) {
        const $kart = $("<div class='vk-sohbet-liste'>").append($("<strong>").text(liste.baslik));
        const $satirlar = $("<ul>").appendTo($kart);
        liste.satirlar.forEach(satir => $satirlar.append($("<li>").text(satir)));
        $kart.appendTo($mesajlar);
        sonaKaydir();
    }

    // Randevu yalnızca kullanıcı bu düğmeye basınca oluşur
    function oneriGoster(kayit) {
        const $kart = balonEkle(kayit.oneri.ozet, "vk-balon-asistan");
        const $onayla = $("<button type='button' class='btn btn-sm btn-primary d-block mt-2'>Onayla</button>");
        $kart.append($onayla);

        $onayla.on("click", function () {
            $onayla.prop("disabled", true);
            jsonGonder("/api/randevular", kayit.oneri)
                .done(function () {
                    $onayla.remove();
                    // Onaylanan öneri saklanmaz; sayfa değişince yeniden onaylanamasın
                    kayitlar = kayitlar.filter(k => k !== kayit);
                    ekle({ tur: "asistan", metin: "Randevu talebiniz oluşturuldu: " + kayit.oneri.ozet });
                })
                .fail(function (xhr) {
                    $onayla.prop("disabled", false);
                    balonEkle(hataMetni(xhr), "vk-balon-hata");
                });
        });
    }

    function jsonGonder(url, veri) {
        return $.ajax({ url: url, method: "POST", contentType: "application/json", data: JSON.stringify(veri) });
    }

    function hataMetni(xhr) {
        return xhr.responseJSON?.detail ?? "İstek gönderilemedi.";
    }

    $("#sohbetFormu").on("submit", function (e) {
        e.preventDefault();
        const metin = $girdi.val().trim();
        if (!metin) return;

        // Modele yalnızca son mesajlar gider
        const mesajlar = kayitlar
            .filter(k => k.metin)
            .slice(-9)
            .map(k => ({ rol: k.tur, metin: k.metin }));
        mesajlar.push({ rol: "kullanici", metin: metin });

        balonEkle(metin, "vk-balon-kullanici");
        $girdi.val("");
        $gonder.prop("disabled", true);
        $oneriler.hide();
        const $bekleme = balonEkle("", "vk-balon-asistan vk-yaziyor")
            .attr({ role: "status", "aria-label": "Asistan yazıyor" })
            .append("<span></span><span></span><span></span>");

        jsonGonder("/api/sohbet", { mesajlar: mesajlar })
            .done(function (sonuc) {
                kayitlar.push({ tur: "kullanici", metin: metin });
                const cevap = sonuc.cevap || "Cevap üretemedim, soruyu başka türlü sorar mısınız?";
                ekle({ tur: "asistan", metin: cevap.slice(0, 4000) });
                sonuc.listeler.forEach(l => ekle({ tur: "liste", baslik: l.baslik, satirlar: l.satirlar }));
                if (sonuc.oneri) ekle({ tur: "oneri", oneri: sonuc.oneri });
                if (sonuc.hayvanKaydiGerekli) ekle({ tur: "hayvanEkle" });
            })
            .fail(function (xhr) {
                balonEkle(hataMetni(xhr), "vk-balon-hata");
            })
            .always(function () {
                $bekleme.remove();
                $gonder.prop("disabled", false);
                $girdi.trigger("focus");
            });
    });

    // Hazır sorular yalnızca sohbet boşken görünür
    $oneriler.toggle(kayitlar.length === 0).on("click", "button", function () {
        $girdi.val($(this).text());
        $("#sohbetFormu").trigger("submit");
    });

    // Ortak bilgisayarda sonraki kişi görmesin diye çıkışta silinir
    $("form[action$='/Account/Logout']").on("submit", () => sessionStorage.removeItem(ANAHTAR));

    // Panel kapalıyken kaydırma çalışmaz; açılınca son mesaja inilir
    $("#sohbet").on("shown.bs.offcanvas", sonaKaydir);

    kayitlar.forEach(goster);
});
