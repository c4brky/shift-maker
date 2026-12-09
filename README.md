# SHIFT MAKER `v3.9.0`

[Türkçe](#turkce) | [English](#english)

---

| in App View | App Customize | Shift Customize | Output Result (PNG/JPG) | Signature Acceptance Form (PDF) |
|---|---|---|---|---|
| ![in-app-view](assets/in-app-view.png) | ![app-customize](assets/app-costumize.png) | ![shift-customize](assets/shift-costumize.png) | ![output-result](assets/output-result.png) | ![signature-acceptance-form](assets/signature-acceptance-form.png) |

---

<a name="turkce"></a>
## Türkçe

Haftalık shift programı oluşturucu. Mağaza, ofis veya ekip için seçtiğiniz herhangi bir başlangıç gününden itibaren **7 günlük** otomatik, adil ve özelleştirilebilir shift planı hazırlar.

<p align="left">
  <a href="https://github.com/c4brky/SHIFT-APP/releases/latest/download/shiftmaker.exe">
    <img src="assets/download.svg" alt="DOWNLOAD" width="186" />
  </a>
</p>

> [!WARNING]
> Windows SmartScreen **"Bilinmeyen uygulama"** uyarısı verebilir. Uygulama dijital olarak imzalanmadığı için bu uyarı normaldir; bir virüs değildir ve kaynak kodu tamamen açıktır.

> [!TIP]
> **Nasıl Açılır?** Uyarı penceresinde **"Ek bilgi"** yazısına tıklayıp **"Yine de çalıştır"** butonuna basarak programı güvenle başlatabilirsiniz. *(İsterseniz indirilen `.exe` dosyasına Sağ Tık → Özellikler → **Engeli kaldır** diyerek uyarıyı kalıcı olarak kapatabilirsiniz.)*

### Özellikler

- **3–50 kişi** arası ekip desteği ve ekibe göre ölçeklenen günlük shift sayıları
- **Sabahçı / Ara Shift / Akşamcı / Gececi / Full / Mesai / İzin** (Haftalık, Yıllık, Ücretli, Ücretsiz İzin) shift tipleri
- **40 hazır renk paleti** ve **özel etiket isimleri** ile tüm shift tiplerini özelleştirme
- **Koyu & Açık tema** desteği (üst çubukta birleşik **TR/EN + Koyu/Açık** geçiş düğmesi)
- **Dinamik tarih aralığı**: Haftanın herhangi bir gününden başlayan 7 günlük plan seçimi
- **Tablo üzerinden tıklayarak düzenleme**: Oluşturulan shift hücrelerine tıklayıp manuel değişiklik yapabilme
- **Çift dil (TR / EN)** desteği (arayüz, ön izleme ve dışa aktarım)
- **PNG / JPG** görsel çıktı ve **İmza Formu PDF** dışa aktarımı
- Haftalık izin ataması (rastgele / belirli gün / tarih aralığı / toplu izin) ve ilk gün rastgele izinde önceki shiftin son günündeki sabahçıyı dikkate alma kuralı
- **Adalet algoritması**, **gececi sonrası sabahçı engeli**, **üst üste max vardiya sınırı** ve **önceki 2 hafta** karşılaştırması
- **Full kalma & Mesai ekleme**: İsteğe bağlı, gün gün çoklu kişi seçimi
- **Mesai saatleri**: Tüm shift tipleri için **00:00 – 23:45** arası (15 dk aralıklarla) özelleştirilebilir
- **Akıllı pencere yönetimi**: İlk açılışta ekranın %90'ı ile başlar ve son pencere boyutu, konumu ile tam ekran durumunu hatırlar
- **Otomatik kayıt, Geçmiş & Sürüm kontrolü**: Tek tıkla geçmişe erişim, geçmişi temizleme ve GitHub Releases üzerinden güncelleme kontrolü

### Kurulum

> [!NOTE]
> **Hazır Exe (Önerilen):** **Releases** bölümünden veya yukarıdaki **DOWNLOAD** butonundan `shiftmaker.exe` dosyasını indirip doğrudan çift tıklayarak çalıştırabilirsiniz. **.NET Runtime gömülüdür**, ek kurulum veya internet bağlantısı gerektirmez.

---

<a name="english"></a>
## English

Weekly shift schedule generator. Creates an automated, fair, and customizable **7-day** shift plan starting from any day of the week for your store, office, or team.

<p align="left">
  <a href="https://github.com/c4brky/SHIFT-APP/releases/latest/download/shiftmaker.exe">
    <img src="assets/download.svg" alt="DOWNLOAD" width="186" />
  </a>
</p>

> [!WARNING]
> Windows SmartScreen may show an **"Unknown publisher"** warning because the binary is not code-signed. This is expected; the source code is completely open.

> [!TIP]
> **How to Run:** Click **"More info"** and then **"Run anyway"**. *(Optionally, right-click the `.exe` → Properties → **Unblock** to disable the prompt permanently.)*

### Features

- **3–50 staff** support with proportional daily shift count options
- **Morning / Mid Shift / Evening / Night / Full / Overtime / Day Off** (Weekly, Annual, Paid, Unpaid Leave) shift types
- **40 curated color presets** and **custom label names** for every shift type
- **Dark & Light themes** with a combined **TR/EN + Dark/Light** split button in the top bar
- **Dynamic date range**: Pick any start date for a 7-day schedule (Monday–Sunday or any international week cycle)
- **Click-to-edit cells**: Click any generated shift cell in the table to manually change it
- **Bilingual (TR / EN)** interface, preview, and exports
- Shareable **PNG / JPG** image export and **Signature Form PDF** export
- Smart leave assignment (random / fixed day / date range / bulk) with cross-week Day-1 random leave priority for the previous shift's last-day Morning worker
- **Fairness algorithm**, **Night-to-Morning prevention**, **max consecutive shift limits**, and **last 2 weeks** similarity prevention
- **Full & Overtime shifts**: Optional per-day multi-person assignment
- **Work hours**: Customizable across **00:00 – 23:45** (15-min steps) for every shift type
- **Smart window persistence**: Starts at 90% of the active monitor on first launch and remembers your last window size, position, and maximized state
- **Auto-save, History & Update check**: One-click history access, clear all history, and built-in GitHub Releases version check

### Setup

> [!NOTE]
> **Ready-to-use Exe (Recommended):** You can download the `shiftmaker.exe` file from the **Releases** section or by clicking the **DOWNLOAD** button above, then simply double-click it to run. The **.NET Runtime is embedded**, so no additional installation or internet connection is required.

---

### Project Structure

```text
├── assets/                       # README screenshots and download button
├── src/shift_maker/              # Main WPF application
│   ├── models/                   # Data models (AppState, CustomizationSettings, WeeklySchedule)
│   ├── services/                 # Generator, persistence, localization, palette, image/PDF export, update check
│   ├── views/                    # Customize, Info, Date Confirm, Leave Range, and App Dialog windows
│   ├── helpers/                  # Windows theme & responsive bounds helpers
│   ├── themes/                   # Dark, Light, and Fluent XAML style dictionaries
│   └── assets/                   # App logo and icon
└── shift_maker.sln               # Solution file
```

### License

MIT

---

*created by c4brky*
