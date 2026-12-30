# İşlərim

Layihələrə bölünən sadə to-do proqramı (Windows 10/11, 64-bit).

## İstifadə

`Hazir\Islerim.exe` faylını istənilən kompüterə köçürün və iki dəfə klikləyin. Quraşdırma, login və internet lazım deyil.

Hər kompüterin öz siyahısı var. Məlumatlar burada saxlanılır:

`%LOCALAPPDATA%\Islerim\islerim.db`

Exe-ni yenisi ilə əvəz edəndə işlər itmir. Ehtiyat nüsxə üçün proqramı bağlayıb `Islerim` qovluğunu bütövlükdə köçürün.

Proqramdakı “Nüsxə saxla” düyməsi bütün işləri bir fayla yazır, “Nüsxə aç” isə həmin faylı istənilən kompüterdə siyahıya əlavə edir.

Pəncərəni bağlayanda proqram saatın yanında açıq qalır ki, xatırlatmalar gəlsin. Tam bağlamaq üçün oradakı işarəyə sağ klikləyib “Proqramı tam bağla” seçin. Exe-ni yeniləməzdən əvvəl də belə bağlayın.

Proqram bir dəfə açılandan sonra Windows ilə birlikdə özü, pəncərəsiz başlayır. Söndürmək üçün saatın yanındakı işarəyə sağ klikləyib “Windows ilə birlikdə açılsın” işarəsini götürün. Exe-nin yerini dəyişsəniz, onu yeni yerdən bir dəfə açın.

“Görünüş” düyməsindən tünd rejim və gözü yormayan isti rəng seçilir. Hər kompüter öz seçimini yadda saxlayır.

Proqram Azərbaycan, İngilis və Rus dillərindədir. Dil yuxarıdakı qlobus düyməsindən seçilir. “Tərcümələri dəyiş” səhifəsində istənilən mətni dəyişmək, “Yeni dil” düyməsi ilə başqa dil əlavə etmək olur. Bunlar həmin kompüterdə, `%LOCALAPPDATA%\Islerim\diller` qovluğunda saxlanılır və yeni versiyada itmir. Hazır mətnlər `Languages\az.json`, `en.json`, `ru.json` fayllarındadır, açarlar üçündə də eyni olmalıdır.

Yeni işin adının əvvəlində və ya sonunda “sabah saat 14:30”, “bu gün” və ya “birigün” yazın. Məsələn, “Sabah saat 14:30 müştəri ilə görüş” yazanda tarixi və qalan adı əvvəlcədən görəcəksiniz. Mətni olduğu kimi saxlamaq üçün təklifin işarəsini götürün. Tarixi özünüz seçsəniz, həmin seçim əsas götürülür. Bu imkan Ctrl+Alt+N pəncərəsində də işləyir. İngiliscə “tomorrow at 14:30” və rusca “завтра в 14:30” kimi ifadələr də tanınır.

“Təkrar xatırlat” yazdığınız dəqiqədən bir, iş tamamlanana qədər bildiriş göndərir.

Bildirişdə “10 dəqiqə sonra” düyməsinin yanındakı oxu seçərək xatırlatmanı 30 dəqiqə, 1 saat və ya sabah saat 09:00-a qədər təxirə sala bilərsiniz. İşin son tarixi və təkrar intervalı dəyişmir.

İşlər günlərə bölünür: görüləcəklər son tarixə, tamamlanmışlar bitdiyi günə görə. Günün və ya işin üstünə klikləyəndə açılır və bağlanır. “Filtr” düyməsi işləri ada, açıqlamaya, günə və saata görə tapır.

Yeni versiya ilk dəfə açılanda siyahının nüsxəsi `%LOCALAPPDATA%\Islerim\ehtiyat` qovluğuna yazılır, son 5 nüsxə saxlanılır. Geri qayıtmaq üçün proqramı tam bağlayın, `islerim.db-wal` və `islerim.db-shm` fayllarını silin, nüsxəni `islerim.db` adı ilə üstünə köçürün.

“Bu gün” səhifəsi bütün layihələrdən bu günün və gecikən işləri göstərir, “Həftəlik hesabat” isə tamamlananları. `Ctrl+Alt+N` istənilən proqramda yeni iş pəncərəsini açır. İşlərə qoşulan fayllar `%LOCALAPPDATA%\Islerim\fayllar` qovluğuna köçürülür, “Nüsxə saxla” menyusundakı ZIP nüsxəsinə daxil edilir. JSON seçsəniz, yalnız işlər və layihələr saxlanılır. “Nüsxə aç” hər iki formatı oxuyur və yalnız siyahıda olmayan işləri əlavə edir. Əlavələrdə məxfi məlumat ola bilər, ZIP faylını etibarlı yerdə saxlayın.

“7 günlük plan” bu gündən başlayaraq bütün layihələrin açıq işlərini göstərir. İşə klikləyərək onu layihədə açın və ya başqa günə sürüşdürün. Saat dəyişmir, xatırlatma yeni tarixə uyğun qurulur.

## Yeni versiya yaymaq

Proqram açılanda və hər 10 dəqiqədən bir GitHub Releases-də yeni versiyaya baxır. Repozitoriyanın adı `ToDoList.csproj` faylında `UpdateRepository` sətrində yazılır (məsələn, `ad/islerim`).

```powershell
.\Yayimla.ps1 -Versiya 1.6.4 -Yenilik "Nə dəyişdi"
```

Skript kodu və `v1.6.4` nişanını GitHub-a göndərir. GitHub proqramı özü yığır, `Islerim.zip` və `surum.json` fayllarını Release-ə qoyur. Sonra skript həmin faylları `Hazir\1.6.4` qovluğuna endirir. Faylları əl ilə yükləmək lazım deyil.

## Verilənlər bazası dəyişəndə

Verilənlər bazasının quruluşu dəyişəndə əvvəlcə miqrasiya əlavə edin:

```powershell
dotnet ef migrations add DeyisiklikAdi -o Data/Migrations
```
