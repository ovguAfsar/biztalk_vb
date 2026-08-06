# Mapping Studio

Mapping Studio; farklı formatlardaki kurumsal veri dosyalarının alınması, analiz edilmesi, doğrulanması, dönüştürülmesi ve hedef sistemlere aktarılması süreçlerini tek bir platform üzerinden yönetmek amacıyla geliştirilmiş bir veri eşleştirme ve pipeline uygulamasıdır.

Uygulama; sabit genişlikli metin, JSON ve Excel gibi farklı dosya türlerini işleyebilir. Fixed-width dosyaların desenini otomatik olarak belirler, kayıtları tanımlanan alan konumlarına göre ayrıştırır ve verileri doğrulama kurallarından geçirir. Kaynak alanlar, görsel eşleştirme ekranı üzerinden hedef alanlarla ilişkilendirilebilir ve gerekli dönüşüm işlemleri uygulanabilir.

Dosyalar kullanıcı tarafından doğrudan yüklenebildiği gibi FTP sunucusundan da alınabilir. Pipeline sonunda oluşturulan çıktılar tarayıcı üzerinden indirilebilir veya isteğe bağlı olarak FTP sunucusuna gönderilebilir. Pipeline adımlarının çalışma durumları ve gerçekleştirdiği işlemler kullanıcı arayüzünden canlı olarak takip edilebilir.

## Temel Özellikler

- Sabit genişlikli dosyalarda otomatik desen tanıma
- TXT, JSON, CSV ve Excel dosyalarını işleme
- Verileri alan konumlarına göre ayrıştırma
- Veri doğrulama ve hata raporlama
- Görsel kaynak-hedef alan eşleştirme
- Alanlara dönüşüm fonksiyonları uygulama
- Yapılandırılabilir pipeline oluşturma
- Pipeline adımlarını canlı takip etme
- FTP sunucusundan dosya alma
- Pipeline çıktısını FTP sunucusuna gönderme
- MongoDB üzerinde mapping, kullanıcı ve çalışma geçmişi saklama
- Rol tabanlı admin ve kullanıcı ekranları
- Ollama ile yapay zekâ destekli eşleştirme önerileri

## Proje Mimarisi

```mermaid
flowchart LR
    User[Kullanıcı] --> Frontend[Angular Frontend]
    Frontend --> API[ASP.NET Core API]

    API --> Auth[Kimlik ve Rol Yönetimi]
    API --> MongoDB[(MongoDB)]
    API --> Ollama[Ollama AI]
    API --> FTPGetter[FTP Getter Adapter]
    API --> FTPSender[FTP Sender Adapter]

    FTPGetter --> FTP[(FTP Server)]
    FTPSender --> FTP

    API --> Pipeline[Pipeline Yönetimi]
    Pipeline --> Pattern[Desen Tanıma]
    Pattern --> Parser[Ayrıştırma]
    Parser --> Validation[Doğrulama]
    Validation --> Mapping[Alan Eşleştirme]
    Mapping --> Transform[Dönüştürme]
    Transform --> Output[Çıktı Oluşturma]
```

## Kullanılan Teknolojiler

- Angular
- TypeScript
- ASP.NET Core
- C#
- MongoDB
- SignalR
- FluentFTP
- Ollama
