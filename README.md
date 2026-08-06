# Mapping Studio

Mapping Studio, farklı dosya formatlarını pipeline adımlarıyla işleyen ve alan eşleştirmesi yapan bir uygulamadır.

## Proje Mimarisi

```mermaid
flowchart LR
    User[Kullanıcı] --> Frontend[Angular Frontend]
    Frontend --> API[.NET Backend API]

    API --> MongoDB[(MongoDB)]
    API --> Ollama[Ollama AI]
    API --> Getter[FTP Getter Adapter]
    API --> Sender[FTP Sender Adapter]

    Getter --> FTP[(FTP Server)]
    Sender --> FTP

    API --> Pipeline[Pipeline Servisi]
    Pipeline --> Pattern[Desen Tanıma]
    Pattern --> Parser[Ayrıştırma]
    Parser --> Validation[Doğrulama]
    Validation --> Mapping[Alan Eşleştirme]
    Mapping --> Output[Çıktı Oluşturma]
```

## Kullanılan Teknolojiler

- Angular
- ASP.NET Core
- MongoDB
- FluentFTP
- SignalR
- Ollama
