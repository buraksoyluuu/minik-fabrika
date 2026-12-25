"""Mağaza sayfası metinleri (App Store + Google Play), 5 dil. Tek kaynak: asc_submit.py ve Play sayfası buradan beslenir.

App Store sınırları: ad 30, alt başlık 30, anahtar kelimeler 100, tanıtım 170, açıklama 4000, yenilikler 4000.
Play sınırları: başlık 30, kısa açıklama 80, tam açıklama 4000.
`python listing.py` sınırları denetler; `python listing.py play` Play'e yapıştırılacak metinleri yazdırır.
"""

SITE = "https://minikfabrika.kilimgame.workers.dev"

# dil → metinler
T = {
    "tr": dict(
        name="Minik Fabrika: Oyuncak Dükkânı",
        subtitle="Renk, şekil ve mantık oyunu",
        keywords="çocuk,boyama,bulmaca,eğitici,atölye,tasarım,okul öncesi,kasaba,robot,zeka,anaokulu,dükkan,5 yaş",
        short="Oyuncak kes, boya, karıştır! 5–10 yaş için renkli ve öğretici oyuncak dükkânı.",
        promo="Üret, boya, sat, kasabanı büyüt ve süsle! Kendi oyuncaklarını tasarla, müşterilerin siparişlerini yetiştir.",
        privacy=SITE + "/gizlilik/",
        whatsnew="""Yeni!
• Testçi geri bildirimiyle düzeltildi: paydos (mola) artık yalnız gerçekten uzun oynayınca çıkar; önceki günlerin süresi sayılmaz.
• Kasaba büyüdü: binalar artık 5 seviye; 6 yeni süs ve dilediğin zaman şenlik.
• Rozet albümü: 24 rozet, her birinin nasıl kazanılacağı sesli ipucuyla.
• Atölyede 3 yeni özel boya: pembe, turkuaz ve gece mavisi.
• Oyun odasında kupa ödülü ve sıradaki boyaya ne kadar kaldığını gösteren çubuk.
• Bulmacalarda usta hedefi: ipucusuz ve ilk denemede bitirene taç.
• Yanlış teslimde Vida neyin eksik olduğunu söyler.
• Ana ekran, dükkân ve fabrika sahnesi yenilendi; ebeveyn köşesinde daha net haftalık özet.
• Birçok hata düzeltmesi.""",
        desc="""Minik Fabrika'da çocuğunuz kendi oyuncak kasabasını kurar!

OYUNCAK DÜKKÂNI
Sevimli müşteriler gelir, balonda ne istediklerini gösterir. Çocuk kalıpla keser, boyar, renkleri karıştırır, oyuncağı teslim eder ve jeton kazanır. Her gün yeni müşteriler, gün sonunda yıldızlar.

ATÖLYE
Gövdeni seç, rengini boya; göz, şapka, teker ya da kanat ekle, kendi oyuncağını tasarla ve ona isim ver. Müşteriler özel sipariş verir: istenen renk ve parça parlar. Oyun odasında yıldız topladıkça altın, gümüş, pembe, turkuaz ve gece mavisi boyalar açılır.

KASABANI BÜYÜT VE SÜSLE
Tasarladığın oyuncağın kopyasını dükkânda sat, jeton kazan. Jetonlarla dükkânını, fabrikanı, atölyeni, oyun odanı ve vitrinini 5. seviyeye kadar büyüt; her büyütme yeni bir parça, oda teması, vitrin yeri ya da ek jeton getirir. Kasaba meydanını 12 süsle donat, dilediğin zaman şenlik yap.

FABRİKA BULMACALARI
Bantları yerleştir, oyuncakları kolilere ulaştır. Adım adım zorlaşan bulmacalar sıra ve yön mantığını geliştirir. İpucusuz ve ilk denemede bitirene usta tacı.

VİTRİN, ROZETLER VE OYUN ODASI
En sevdiğin oyuncakları vitrine koy, dokununca dans etsinler; her gün bir ziyaretçi gelir. 24 rozetlik albümünü doldur. Oyun odasında kendi oyuncaklarınla sepet oyunu oyna, kupaları topla.

KOLAY OYNANIR
Robot Vida sıradaki adımı söyler. Tüm yönergeler seslidir ve siparişler resimlidir; okuma bilmeyen çocuklar da oynayabilir. Kaybetmek yok: yanlış oyuncakta Vida neyin eksik olduğunu anlatır.

AİLELER İÇİN
• 5–10 yaş için tasarlandı.
• Hesap gerekmez; ad ya da e-posta istenmez. İnternetsiz de oynanır.
• Satın almalar ve dış bağlantılar ebeveyn kapısının arkasındadır.
• Ebeveyn köşesinde haftalık özet, paydos süresi, yaş ve dil ayarı (veriler cihazda kalır).
• Reklamlar kişiselleştirilmez, yalnız etkinlik aralarında gösterilir; ilk gün reklam yoktur, 7 yaşından küçüklere ödüllü reklam gösterilmez.
• Tam Fabrika tek seferlik satın alımla tüm katları açar ve reklamları kaldırır. Abonelik yok.
• Dinozor, Uzay, Masal ve Deniz tema paketleri isteğe bağlıdır; her biri bir kez ücretsiz denenebilir.
• Türkçe, İngilizce, İspanyolca, Almanca ve Arapça.
"""),
    "en": dict(
        name="Minik Fabrika: Toy Shop",
        subtitle="Kids toy maker & logic puzzles",
        keywords="factory,workshop,design,paint,colors,shapes,preschool,learning,educational,children,build,town,game",
        short="Cut, paint and mix colors! A colorful, playful toy shop for kids aged 5–10.",
        promo="No pop-up ads, no subscription. A calm toy shop where kids 5–10 plan, design and sell their own toys while practicing sequencing and color mixing.",
        privacy=SITE + "/privacy/",
        whatsnew="""New!
• Fixed from tester feedback: the play-break now appears only after a real long session; earlier days no longer count.
• The town grew: buildings now have 5 levels, with 6 new decorations and a festival whenever you like.
• Badge album: 24 badges, each with a spoken hint on how to earn it.
• 3 new special paints in the workshop: pink, turquoise and night blue.
• Playroom: a cup prize and a bar that shows how close the next paint is.
• Puzzle master goal: a crown for finishing with no hints on the first try.
• After a wrong delivery, Vida tells you what was missing.
• Refreshed home screen, shop and factory scene; a clearer weekly summary for parents.
• Many fixes.""",
        desc="""In Minik Fabrika your child builds a toy town of their own!

TOY SHOP
Cute customers come in and show what they want in a speech bubble. Your child cuts the shape, paints it, mixes colors, hands the toy over and earns coins. New customers every day, stars at the end of the day.

WORKSHOP
Pick a body, paint it, add eyes, a hat, wheels or wings, design your very own toy and give it a name. Customers place special orders: the color and part they want light up. Collect stars in the playroom to unlock gold, silver, pink, turquoise and night-blue paint.

GROW AND DECORATE YOUR TOWN
Sell copies of the toys you designed and earn coins. Use them to grow your shop, factory, workshop, playroom and showcase up to level 5; every upgrade brings a new part, a room theme, a showcase spot or extra coins. Fill the town square with 12 decorations and throw a festival whenever you like.

FACTORY PUZZLES
Lay conveyor belts and get the toys to their boxes. The puzzles get harder step by step and build sequencing and direction skills. Finish with no hints on the first try to earn the master crown.

SHOWCASE, BADGES AND PLAYROOM
Put your favorite toys in the showcase and tap them to make them dance; a visitor drops by every day. Fill your album of 24 badges. Play the basket game with your own toys in the playroom and collect cups.

EASY TO PLAY
Vida the robot tells you what to do next. Every instruction is spoken and orders are shown as pictures, so children who cannot read yet can play too. There is no losing: after a wrong toy, Vida explains what was missing.

FOR FAMILIES
• Designed for ages 5–10.
• No account needed; we never ask for a name or email. Works offline.
• Purchases and outside links are behind a parental gate.
• Grown-up corner with a weekly summary, break timer, age and language settings (data stays on the device).
• Ads are non-personalized and appear only between activities; no ads on the first day and no rewarded ads for children under 7.
• Full Factory is a one-time purchase that unlocks every floor and removes ads. No subscription.
• Dinosaur, Space, Fairy Tale and Sea theme packs are optional; each can be tried once for free.
• English, Turkish, Spanish, German and Arabic.
"""),
    "es": dict(
        name="Minik Fabrika: Juguetería",
        subtitle="Juego de lógica para niños",
        keywords="juguetes,fábrica,taller,colores,formas,puzles,educativo,infantil,aprender,preescolar,diseñar,pintar",
        short="¡Corta, pinta y mezcla colores! Una juguetería divertida para niños de 5 a 10.",
        promo="¡Crea, pinta, vende y haz crecer tu pueblo! Diseña tus propios juguetes y prepara los pedidos de tus clientes.",
        privacy=SITE + "/privacy/",
        whatsnew="""¡Novedades!
• Corregido gracias a los testers: la pausa solo aparece tras una sesión larga real; los días anteriores ya no cuentan.
• El pueblo ha crecido: los edificios tienen ahora 5 niveles, hay 6 adornos nuevos y fiesta cuando quieras.
• Álbum de medallas: 24 medallas, cada una con una pista hablada para conseguirla.
• 3 pinturas especiales nuevas en el taller: rosa, turquesa y azul noche.
• Sala de juegos: premio de copa y una barra que muestra cuánto falta para la siguiente pintura.
• Reto maestro en los puzles: corona por terminar sin pistas y a la primera.
• Tras una entrega equivocada, Vida te dice qué faltaba.
• Pantalla de inicio, juguetería y escena de la fábrica renovadas; resumen semanal más claro para los padres.
• Muchas correcciones.""",
        desc="""¡En Minik Fabrika tu hijo construye su propio pueblo de juguetes!

JUGUETERÍA
Llegan clientes simpáticos y muestran en un bocadillo lo que quieren. El niño corta la forma, la pinta, mezcla colores, entrega el juguete y gana monedas. Clientes nuevos cada día y estrellas al final de la jornada.

TALLER
Elige un cuerpo, píntalo, añade ojos, sombrero, ruedas o alas, diseña tu propio juguete y ponle nombre. Los clientes hacen pedidos especiales: el color y la pieza que piden se iluminan. Reúne estrellas en la sala de juegos para desbloquear pintura dorada, plateada, rosa, turquesa y azul noche.

HAZ CRECER Y DECORA TU PUEBLO
Vende copias de los juguetes que diseñaste y gana monedas. Con ellas, amplía tu juguetería, fábrica, taller, sala de juegos y vitrina hasta el nivel 5; cada mejora trae una pieza nueva, un tema para la sala, un hueco en la vitrina o monedas extra. Llena la plaza del pueblo con 12 adornos y organiza una fiesta cuando quieras.

PUZLES DE LA FÁBRICA
Coloca las cintas transportadoras y lleva los juguetes a sus cajas. Los puzles se complican paso a paso y entrenan el orden y la orientación. Termina sin pistas y a la primera para ganar la corona de maestro.

VITRINA, MEDALLAS Y SALA DE JUEGOS
Pon tus juguetes favoritos en la vitrina y tócalos para que bailen; cada día llega un visitante. Completa tu álbum de 24 medallas. En la sala de juegos, encesta tus propios juguetes y colecciona copas.

FÁCIL DE JUGAR
El robot Vida dice cuál es el siguiente paso. Todas las instrucciones tienen voz y los pedidos se muestran con dibujos, así que también pueden jugar los niños que aún no leen. Aquí nunca se pierde: si el juguete no es el correcto, Vida explica qué faltaba.

PARA LAS FAMILIAS
• Pensado para niños de 5 a 10 años.
• Sin cuenta; nunca pedimos nombre ni correo. Funciona sin conexión.
• Las compras y los enlaces externos están detrás de un control parental.
• Rincón de mayores con resumen semanal, temporizador de descansos y ajustes de edad e idioma (los datos se quedan en el dispositivo).
• Los anuncios no son personalizados y solo aparecen entre actividades; el primer día no hay anuncios y los menores de 7 años no ven anuncios con recompensa.
• Fábrica completa es una compra única que desbloquea todos los pisos y quita los anuncios. Sin suscripción.
• Los packs temáticos de dinosaurios, espacio, cuentos y mar son opcionales; cada uno se puede probar gratis una vez.
• Español, inglés, turco, alemán y árabe.
"""),
    "de": dict(
        name="Minik Fabrika: Spielzeugladen",
        subtitle="Logik-Lernspiel für Kinder",
        keywords="spielzeug,fabrik,werkstatt,farben,formen,puzzle,rätsel,lernen,vorschule,basteln,malen,kinderspiel",
        short="Schneiden, malen, Farben mischen! Ein bunter Spielzeugladen für Kinder von 5–10.",
        promo="Bauen, malen, verkaufen und die eigene Stadt wachsen lassen! Entwirf dein eigenes Spielzeug und erfülle die Wünsche deiner Kunden.",
        privacy=SITE + "/privacy/",
        whatsnew="""Neu!
• Dank Tester-Feedback behoben: Die Spielpause erscheint nur nach wirklich langem Spielen; frühere Tage zählen nicht mehr.
• Die Stadt ist gewachsen: Gebäude haben jetzt 5 Stufen, dazu 6 neue Dekorationen und ein Stadtfest, wann immer du willst.
• Abzeichen-Album: 24 Abzeichen, jedes mit gesprochenem Tipp, wie man es bekommt.
• 3 neue Spezialfarben in der Werkstatt: Rosa, Türkis und Nachtblau.
• Spielzimmer: Pokalprämie und ein Balken, der zeigt, wie nah die nächste Farbe ist.
• Meisterziel in den Rätseln: eine Krone für alle, die ohne Tipp und im ersten Versuch fertig werden.
• Nach einer falschen Lieferung sagt Vida, was gefehlt hat.
• Startbildschirm, Laden und Fabrikszene überarbeitet; klarere Wochenübersicht für Eltern.
• Viele Fehlerbehebungen.""",
        desc="""In Minik Fabrika baut dein Kind seine eigene Spielzeugstadt!

SPIELZEUGLADEN
Niedliche Kunden kommen herein und zeigen in einer Sprechblase, was sie möchten. Dein Kind schneidet die Form aus, bemalt sie, mischt Farben, übergibt das Spielzeug und verdient Münzen. Jeden Tag neue Kunden, am Abend gibt es Sterne.

WERKSTATT
Wähle einen Körper, male ihn an, füge Augen, Hut, Räder oder Flügel hinzu, entwirf dein ganz eigenes Spielzeug und gib ihm einen Namen. Kunden geben Sonderbestellungen auf: Die gewünschte Farbe und das gewünschte Teil leuchten. Sammle im Spielzimmer Sterne und schalte goldene, silberne, rosa, türkise und nachtblaue Farbe frei.

STADT AUSBAUEN UND SCHMÜCKEN
Verkaufe Kopien deiner Entwürfe und verdiene Münzen. Baue damit Laden, Fabrik, Werkstatt, Spielzimmer und Vitrine bis Stufe 5 aus; jeder Ausbau bringt ein neues Teil, ein Zimmerthema, einen Vitrinenplatz oder Extra-Münzen. Schmücke den Stadtplatz mit 12 Dekorationen und feiere ein Stadtfest, wann immer du willst.

FABRIK-RÄTSEL
Lege Förderbänder und bringe die Spielzeuge zu ihren Kartons. Die Rätsel werden Schritt für Schritt schwerer und fördern das Denken in Reihenfolgen und Richtungen. Wer ohne Tipp und im ersten Versuch fertig wird, bekommt die Meisterkrone.

VITRINE, ABZEICHEN UND SPIELZIMMER
Stelle deine Lieblingsspielzeuge in die Vitrine und tippe sie an, damit sie tanzen; jeden Tag kommt ein Besucher. Fülle dein Album mit 24 Abzeichen. Spiele im Spielzimmer das Korbspiel mit deinen eigenen Spielzeugen und sammle Pokale.

LEICHT ZU SPIELEN
Roboter Vida sagt, was als Nächstes kommt. Alle Anweisungen werden gesprochen und Bestellungen als Bilder gezeigt, sodass auch Kinder mitspielen können, die noch nicht lesen. Verlieren gibt es nicht: Bei einem falschen Spielzeug erklärt Vida, was gefehlt hat.

FÜR FAMILIEN
• Für Kinder von 5 bis 10 Jahren entwickelt.
• Kein Konto nötig; wir fragen nie nach Name oder E-Mail. Funktioniert offline.
• Käufe und externe Links liegen hinter einer Elternsperre.
• Eltern-Ecke mit Wochenübersicht, Pausen-Timer sowie Alters- und Spracheinstellung (die Daten bleiben auf dem Gerät).
• Werbung ist nicht personalisiert und erscheint nur zwischen Aktivitäten; am ersten Tag gibt es keine Werbung und für Kinder unter 7 Jahren keine Belohnungsvideos.
• „Ganze Fabrik“ ist ein Einmalkauf, der alle Etagen freischaltet und die Werbung entfernt. Kein Abo.
• Die Themenpakete Dinos, Weltraum, Märchen und Meer sind optional; jedes kann einmal kostenlos ausprobiert werden.
• Deutsch, Englisch, Türkisch, Spanisch und Arabisch.
"""),
    "ar": dict(
        name="Minik Fabrika: متجر الألعاب",
        subtitle="ألوان وأشكال ومنطق للأطفال",
        keywords="ألعاب,مصنع,ورشة,ألوان,أشكال,ألغاز,تعليمية,أطفال,تلوين,تصميم,روضة,ذكاء,بلدة",
        short="قُصّ ولوّن وامزج الألوان! متجر ألعاب ممتع وتعليمي للأطفال من 5 إلى 10 سنوات.",
        promo="اصنع ولوّن وبِع وكبّر بلدتك وزيّنها! صمّم ألعابك الخاصة وجهّز طلبات زبائنك.",
        privacy=SITE + "/privacy/",
        whatsnew="""جديد!
• تم الإصلاح بفضل المختبرين: تظهر الاستراحة فقط بعد لعب طويل فعلًا، ولم تعد الأيام السابقة تُحتسب.
• كبرت البلدة: للمباني الآن 5 مستويات، مع 6 زينات جديدة واحتفال متى شئت.
• ألبوم الأوسمة: 24 وسامًا، ولكل وسام تلميح منطوق يشرح طريقة الفوز به.
• 3 ألوان خاصة جديدة في الورشة: وردي وفيروزي وأزرق ليلي.
• غرفة الألعاب: جائزة للكأس وشريط يبيّن كم بقي للّون التالي.
• هدف المحترف في الألغاز: تاج لمن ينهي اللغز بلا تلميح ومن أول محاولة.
• بعد تسليم لعبة خاطئة يخبرك «فيدا» بما كان ينقصها.
• تجديد الشاشة الرئيسية والمتجر ومشهد المصنع؛ ملخص أسبوعي أوضح للوالدين.
• إصلاحات كثيرة.""",
        desc="""في Minik Fabrika يبني طفلك بلدة الألعاب الخاصة به!

متجر الألعاب
يأتي زبائن لطفاء ويُظهرون ما يريدونه في فقاعة. يقصّ الطفل الشكل ويلوّنه ويمزج الألوان ثم يسلّم اللعبة ويكسب العملات. زبائن جدد كل يوم ونجوم في نهاية اليوم.

الورشة
اختر جسمًا ولوّنه وأضف عيونًا وقبعة وعجلات أو أجنحة، وصمّم لعبتك الخاصة وسمِّها. يطلب الزبائن طلبات خاصة: يلمع اللون والقطعة المطلوبان. اجمع النجوم في غرفة الألعاب لتفتح الألوان الذهبي والفضي والوردي والفيروزي والأزرق الليلي.

كبّر بلدتك وزيّنها
بِع نسخًا من الألعاب التي صمّمتها واكسب العملات. كبّر بها المتجر والمصنع والورشة وغرفة الألعاب والمعرض حتى المستوى 5؛ كل تكبير يجلب قطعة جديدة أو سمة للغرفة أو مكانًا في المعرض أو عملات إضافية. زيّن ساحة البلدة بـ12 زينة وأقم احتفالًا متى شئت.

ألغاز المصنع
ضع السيور الناقلة وأوصل الألعاب إلى صناديقها. تزداد الألغاز صعوبة خطوة بخطوة وتنمّي مهارات الترتيب والاتجاهات. أنهِ اللغز بلا تلميح ومن أول محاولة لتنال تاج المحترف.

المعرض والأوسمة وغرفة الألعاب
ضع ألعابك المفضلة في المعرض والمسها لترقص؛ يأتي زائر كل يوم. أكمل ألبومك المكوّن من 24 وسامًا. العب لعبة السلة بألعابك في غرفة الألعاب واجمع الكؤوس.

سهلة اللعب
الروبوت «فيدا» يخبرك بالخطوة التالية. كل التعليمات منطوقة والطلبات مصوّرة، فيستطيع الأطفال الذين لا يقرؤون بعدُ أن يلعبوا أيضًا. لا خسارة هنا: إذا كانت اللعبة غير صحيحة يشرح «فيدا» ما الذي ينقصها.

للعائلات
• مصمَّمة للأعمار من 5 إلى 10 سنوات.
• لا حاجة إلى حساب؛ لا نطلب اسمًا ولا بريدًا إلكترونيًا. تعمل بدون إنترنت.
• المشتريات والروابط الخارجية خلف بوابة للوالدين.
• ركن الكبار فيه ملخص أسبوعي ومؤقت للاستراحة وإعدادات العمر واللغة (تبقى البيانات على الجهاز).
• الإعلانات غير مخصَّصة وتظهر فقط بين الأنشطة؛ لا إعلانات في اليوم الأول ولا إعلانات بمكافأة لمن هم دون 7 سنوات.
• «المصنع الكامل» شراء لمرة واحدة يفتح كل الطوابق ويزيل الإعلانات. بلا اشتراك.
• حزم السمات (الديناصورات والفضاء والحكايات والبحر) اختيارية؛ يمكن تجربة كل واحدة مجانًا مرة واحدة.
• العربية والإنجليزية والتركية والإسبانية والألمانية.
"""),
}

def _respell(t, pairs):
    """İngilizce metnin yazım varyantı (İngiltere/Avustralya/Kanada): aynı metin, yerel yazım."""
    out = dict(t)
    for k in ("subtitle", "keywords", "short", "promo", "whatsnew", "desc"):
        for x, y in pairs:
            out[k] = out[k].replace(x, y).replace(x.capitalize(), y.capitalize())
    return out


# Çoğu ülkenin App Store'u, kendi dili yoksa "English (U.K.)" sayfasını gösterir; o da yoksa uygulamanın ana dilini
# (bizde ana dil 1.6.2 yayınlanana kadar Türkçe). Bu yüzden İngilizce üç yazım varyantıyla da yüklenir.
T["en-gb"] = _respell(T["en"], [("colors", "colours"), ("color", "colour"), ("favorite", "favourite"), ("personalized", "personalised"), ("practicing", "practising")])
T["en-ca"] = _respell(T["en"], [("colors", "colours"), ("color", "colour"), ("favorite", "favourite")])

# App Store dil kodu → metin dili. İlk sıradaki ana dil (dünya geneli: çevirisi olmayan ülkeler İngilizce görür).
ASC_LOCALES = [("en-US", "en"), ("en-GB", "en-gb"), ("en-AU", "en-gb"), ("en-CA", "en-ca"), ("tr", "tr"),
               ("es-ES", "es"), ("es-MX", "es"), ("de-DE", "de"), ("ar-SA", "ar")]
# Google Play dil kodu → metin dili
PLAY_LOCALES = [("en-US", "en"), ("tr-TR", "tr"), ("es-ES", "es"), ("es-419", "es"), ("es-US", "es"), ("de-DE", "de"), ("ar", "ar")]

# Uygulama içi ürünler: ürün → dil → (ad ≤30, açıklama ≤45)
IAP = {
    "minikfabrika.full": {
        "tr": ("Tam Fabrika", "Tüm katlar ve reklamsız oyun. Tek seferlik."),
        "en": ("Full Factory", "All floors and no ads. One-time purchase."),
        "es": ("Fábrica completa", "Todos los pisos y sin anuncios. Pago único."),
        "de": ("Ganze Fabrik", "Alle Etagen, keine Werbung. Einmalkauf."),
        "ar": ("المصنع الكامل", "كل الطوابق وبلا إعلانات. شراء لمرة واحدة."),
    },
    "minikfabrika.pack.dino": {
        "tr": ("Dinozor Vadisi", "1 dinozor gövdesi ve 4 parça."),
        "en": ("Dino Valley", "1 dinosaur body and 4 parts."),
        "es": ("Valle Dino", "1 cuerpo de dinosaurio y 4 piezas."),
        "de": ("Dino-Tal", "1 Dino-Körper und 4 Teile."),
        "ar": ("وادي الديناصورات", "جسم ديناصور واحد و4 قطع."),
    },
    "minikfabrika.pack.uzay": {
        "tr": ("Uzay Yolu", "1 roket gövdesi ve 4 parça."),
        "en": ("Space Trip", "1 rocket body and 4 parts."),
        "es": ("Viaje Espacial", "1 cuerpo de cohete y 4 piezas."),
        "de": ("Weltraumreise", "1 Raketen-Körper und 4 Teile."),
        "ar": ("رحلة الفضاء", "جسم صاروخ واحد و4 قطع."),
    },
    "minikfabrika.pack.masal": {
        "tr": ("Masal Diyarı", "1 tek boynuzlu at gövdesi ve 4 parça."),
        "en": ("Fairy Land", "1 unicorn body and 4 parts."),
        "es": ("Tierra de Cuentos", "1 cuerpo de unicornio y 4 piezas."),
        "de": ("Märchenland", "1 Einhorn-Körper und 4 Teile."),
        "ar": ("أرض الحكايات", "جسم حصان وحيد القرن و4 قطع."),
    },
    "minikfabrika.pack.deniz": {
        "tr": ("Deniz Altı", "1 denizaltı gövdesi ve 4 parça."),
        "en": ("Under the Sea", "1 submarine body and 4 parts."),
        "es": ("Bajo el Mar", "1 cuerpo de submarino y 4 piezas."),
        "de": ("Unter dem Meer", "1 U-Boot-Körper und 4 Teile."),
        "ar": ("تحت البحر", "جسم غواصة واحد و4 قطع."),
    },
    "minikfabrika.allpacks": {
        "tr": ("Tüm paketler + reklamsız", "Tüm tema paketleri ve reklamsız oyun."),
        "en": ("All packs + no ads", "All theme packs and no ads."),
        "es": ("Todos los packs + sin anuncios", "Todos los packs temáticos y sin anuncios."),
        "de": ("Alle Pakete + keine Werbung", "Alle Themenpakete und keine Werbung."),
        "ar": ("كل الحزم + بلا إعلانات", "كل حزم السمات وبلا إعلانات."),
    },
}


for _per in IAP.values():   # ürün adlarında İngilizce varyantlar aynı
    _per["en-gb"] = _per["en-ca"] = _per["en"]


def check():
    bad = []
    for lang, t in T.items():
        for key, lim in (("name", 30), ("subtitle", 30), ("keywords", 100), ("short", 80), ("promo", 170), ("desc", 4000), ("whatsnew", 4000)):
            n = len(t[key])
            if n > lim: bad.append(f"{lang}.{key}: {n} > {lim}")
            print(f"{lang:3} {key:9} {n:5}/{lim}")
    for pid, per in IAP.items():
        for lang, (n, d) in per.items():
            if len(n) > 30: bad.append(f"{pid}.{lang}.ad: {len(n)} > 30")
            if len(d) > 45: bad.append(f"{pid}.{lang}.açıklama: {len(d)} > 45")
    return bad


if __name__ == "__main__":
    import sys
    if len(sys.argv) > 1 and sys.argv[1] == "play":
        for code, lang in PLAY_LOCALES:
            t = T[lang]
            print(f"===== {code}\nBAŞLIK: {t['name']}\nKISA: {t['short']}\nTAM:\n{t['desc']}")
        sys.exit(0)
    b = check()
    print("SORUN:" if b else "TAMAM", *b, sep="\n  " if b else " ")
    sys.exit(1 if b else 0)
