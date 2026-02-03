# Telegram AI Reminder Bot

Bot Telegram thông minh giúp quản lý và nhắc nhở sự kiện với khả năng xử lý ngôn ngữ tự nhiên bằng AI.

## 🌟 Tính năng

- **Quản lý sự kiện**: Tạo, xem, sửa, xóa sự kiện/nhắc nhở
- **Nhắc nhở thông minh**: Tự động gửi thông báo qua Telegram khi đến hạn
- **AI Chat Bot**: Tương tác tự nhiên với bot qua Telegram
- **Web Interface**: Giao diện web để quản lý sự kiện dễ dàng
- **Timezone Support**: Hỗ trợ múi giờ Việt Nam (GMT+7)

## 📋 Yêu cầu hệ thống

- **.NET 8.0 SDK** hoặc cao hơn
- **MySQL 8.0** hoặc cao hơn
- **Ollama** (tùy chọn - cho tính năng AI chat)
- **Telegram Bot Token** (tạo qua [@BotFather](https://t.me/botfather))

## 🚀 Cài đặt

### Bước 1: Clone repository

```bash
git clone <repository-url>
cd TelegramAIReminder
```

### Bước 2: Cài đặt MySQL

1. Cài đặt MySQL Server 8.0+
2. Tạo database:

```sql
CREATE DATABASE reminder CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

### Bước 3: Cấu hình ứng dụng

1. Copy file cấu hình mẫu:

```bash
cd TelegramReminderBot
cp appsettings.example.json appsettings.json
```

2. Chỉnh sửa `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "MySql": "server=localhost;port=3306;database=reminder;user=root;password=YOUR_MYSQL_PASSWORD"
  },
  "Telegram": {
    "BotToken": "YOUR_BOT_TOKEN_FROM_BOTFATHER",
    "ChatId": "YOUR_TELEGRAM_CHAT_ID"
  },
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "Model": "llama2"
  }
}
```

**Lấy Telegram Bot Token:**
1. Chat với [@BotFather](https://t.me/botfather)
2. Gửi lệnh `/newbot`
3. Làm theo hướng dẫn để tạo bot
4. Copy token nhận được

**Lấy Chat ID:**
1. Chat với bot của bạn
2. Truy cập: `https://api.telegram.org/bot<YOUR_BOT_TOKEN>/getUpdates`
3. Tìm giá trị `"chat":{"id":...}`

### Bước 4: Cài đặt Ollama (tùy chọn)

Nếu muốn sử dụng tính năng AI chat:

1. Tải và cài đặt [Ollama](https://ollama.ai)
2. Tải model:

```bash
ollama pull llama2
```

3. Chạy Ollama service (thường tự động chạy)

### Bước 5: Restore dependencies

```bash
dotnet restore
```

### Bước 6: Chạy ứng dụng

```bash
dotnet run
```

Ứng dụng sẽ chạy tại: `http://localhost:5000`

## 📱 Sử dụng

### Web Interface

Truy cập `http://localhost:5000` để:
- Xem danh sách sự kiện
- Tạo sự kiện mới
- Chỉnh sửa/xóa sự kiện

### Telegram Bot

Chat với bot của bạn trên Telegram:
- `/start` - Bắt đầu
- Gửi tin nhắn tự nhiên như: "Nhắc tôi họp lúc 3 giờ chiều mai"
- Bot sẽ xử lý và tạo nhắc nhở tự động

## 🏗️ Cấu trúc project

```
TelegramAIReminder/
├── TelegramReminderBot/
│   ├── Controllers/       # API Controllers
│   ├── Data/             # Database Context
│   ├── Models/           # Data Models
│   ├── Services/         # Business Logic
│   │   ├── TelegramLongPollingService.cs
│   │   ├── TelegramNotificationService.cs
│   │   ├── ReminderSchedulerService.cs
│   │   ├── OllamaService.cs
│   │   └── ...
│   ├── Views/            # Web Views
│   ├── Program.cs        # Entry point
│   └── appsettings.json  # Configuration (không commit)
└── TelegramAIReminder.sln
```

## 🔧 Production Deployment

### Cấu hình cho Production

1. Tạo file `appsettings.Production.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "MySql": "server=YOUR_PROD_SERVER;port=3306;database=reminder;user=prod_user;password=STRONG_PASSWORD"
  }
}
```

2. Build ứng dụng:

```bash
dotnet publish -c Release -o ./publish
```

3. Chạy ở chế độ production:

```bash
cd publish
ASPNETCORE_ENVIRONMENT=Production dotnet TelegramReminderBot.dll
```

### Deploy lên Server

**Linux (systemd service):**

Tạo file `/etc/systemd/system/telegram-reminder.service`:

```ini
[Unit]
Description=Telegram Reminder Bot
After=network.target

[Service]
WorkingDirectory=/opt/telegram-reminder
ExecStart=/usr/bin/dotnet /opt/telegram-reminder/TelegramReminderBot.dll
Restart=always
RestartSec=10
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production

[Install]
WantedBy=multi-user.target
```

Khởi động service:

```bash
sudo systemctl enable telegram-reminder
sudo systemctl start telegram-reminder
```

## 🐛 Troubleshooting

**Lỗi kết nối MySQL:**
- Kiểm tra MySQL service đang chạy
- Xác nhận thông tin kết nối trong `appsettings.json`
- Kiểm tra firewall cho phép kết nối port 3306

**Bot không nhận tin nhắn:**
- Kiểm tra Bot Token đúng
- Đảm bảo đã chat với bot ít nhất 1 lần
- Kiểm tra ChatId chính xác

**Lỗi Ollama:**
- Kiểm tra Ollama service đang chạy
- Xác nhận model đã được tải: `ollama list`
- Kiểm tra URL trong config: `http://localhost:11434`

## 📝 License

MIT License

## 👤 Tác giả

Trần Đức Hải

## 🤝 Đóng góp

Mọi đóng góp đều được hoan nghênh! Hãy tạo issue hoặc pull request.
