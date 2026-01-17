# Good Level Up - Blast Game Case Study

![Unity](https://img.shields.io/badge/Unity-2022.3%20LTS-black) ![C#](https://img.shields.io/badge/Language-C%23-blue) ![Status](https://img.shields.io/badge/Status-Completed-green)

Good Job Games yaz stajı başvurusu kapsamında geliştirilen, "Collapse / Blast" mekaniğine sahip, performans odaklı ve akıcı (juicy) bir mobil bulmaca oyunu prototipidir.

## Oyun Mekanikleri ve Özellikler

Bu proje, temel Blast mekaniğinin ötesine geçerek aşağıdaki özellikleri içerir:

* **Dinamik Grid Sistemi:** Değişken $M \times N$ boyutlarında çalışabilen esnek tahta yapısı.
* **Match & Blast:** Aynı renkteki bitişik blokların (en az 2) tıklanarak yok edilmesi.
* **Özel Güçlendiriciler (Power-ups):**
    * **Roket:** Satır veya sütunu temizler ($A$ eşiği).
    * **Bomba:** Çevresindeki alanı patlatır ($B$ eşiği).
    * **Renk Bombası:** Sahadaki o renkteki tüm taşları temizler ($C$ eşiği).
* **Gelişmiş Kombo Sistemi:** İki özel taş yan yana geldiğinde birleşerek daha büyük etki yaratır (Örn: Çift Bomba = Mega Patlama, Roket + Bomba = 3'lü Haç Patlaması).
* **Akıllı Karıştırma (Deadlock Handling):** Yapılacak hamle kalmadığında oyun kilitlenmez; tahta, en az bir eşleşmeyi garanti edecek şekilde otomatik olarak karıştırılır.
* **Görsel Akıcılık (Juiciness):** DOTween kütüphanesi kullanılarak hazırlanan yumuşak düşüş, sekme (bounce) ve yok olma animasyonları.

## 🛠 Teknik Mimari ve Optimizasyon

Proje geliştirilirken performans (CPU/Memory) ve kod okunabilirliği ön planda tutulmuştur.

### 1. Algoritmalar
* **BFS (Breadth-First Search):** Blok gruplarını ve eşleşmeleri tespit etmek için optimize edilmiş, rekürsif olmayan arama algoritması kullanılmıştır.
* **Shuffle Algorithm:** Kilitlenme (Deadlock) durumunda rastgelelik yerine deterministik bir yaklaşımla oynanabilir bir tahta üretir.

### 2. Tasarım Desenleri (Design Patterns)
* **Object Pooling:** `PoolManager` sınıfı ile bloklar ve patlama efektleri sürekli yok edilip (Destroy) yeniden oluşturulmak (Instantiate) yerine bir havuzda tutulur. Bu sayede Garbage Collection (GC) yükü minimize edilmiştir.
* **Singleton:** `ScoreManager` ve `PoolManager` gibi global erişim gerektiren yöneticilerde kullanılmıştır.

### 3. Kullanılan Kütüphaneler
* **DOTween:** Animasyon ve geçiş efektleri için.

## 📂 Kurulum ve Çalıştırma

Projeyi yerel ortamınızda çalıştırmak için:

1.  Bu repoyu klonlayın:
    ```bash
    git clone [https://github.com/EnesArdaCanli/Good-Level-Up-Case.git](https://github.com/EnesArdaCanli/Good-Level-Up-Case.git)
    ```
    *(Not: Linkteki kullanıcı adını kendi GitHub kullanıcı adınızla değiştirmeyi unutmayın)*

2.  Unity Hub üzerinden **Unity 2022.3 (LTS)** sürümü ile projeyi açın.
3.  `Scenes/MainScene` sahnesini açın.
4.  Play butonuna basın.

## 📝 Geliştirici Notları ve Gelecek Planları

Şu anki sürüm "Faz 2: Mantık ve Optimizasyon" aşamasındadır. İlerleyen süreçte eklenmesi planlanan özellikler (Roadmap):

* [ ] Oyun akışının (Input, Animasyon, Bekleme) formal bir State Machine ile yönetilmesi.
* [ ] Oyun ayarlarının (Grid boyutu, Renkler) ScriptableObject yapısına taşınması.
* [ ] UI cilalamaları (Win/Lose ekranları).

## 👨‍💻 Geliştirici

**Enes Arda Canlı**
* Yazılım Mühendisliği Öğrencisi