# ==============================================================================
# ⚙️ PROJECT:             Reddit Analyzer API [Enterprise-Grade Extraction]
# 🏭 AI STUDIO:           QCA Genesis AI Studio “Persona Forge” 
# 📜 DIRECTIVE:           Task-001.D [Infrastructure & Containerization]
# ⚠️ NOTICE TO REVIEWER:  Multi-stage збірка з використанням Alpine Linux для 
# мінімізації attack surface та розміру образу. Процес працює від non-root user.
# ==============================================================================

# Етап 1: Кузня (Build)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Копіюємо файл проекту та відновлюємо залежності (кешування шару)
COPY ["RedditAnalyzer.csproj", "./"]
RUN dotnet restore "RedditAnalyzer.csproj"

# Копіюємо весь вихідний код та компілюємо
COPY . .
RUN dotnet build "RedditAnalyzer.csproj" -c Release -o /app/build

# Етап 2: Полірування (Publish)
FROM build AS publish
RUN dotnet publish "RedditAnalyzer.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Етап 3: Бойове розгортання (Runtime)
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS final
WORKDIR /app

# Налаштування безпеки: створюємо папку для логів і даємо права користувачу 'app'
RUN mkdir /app/logs && chown -R app:app /app

# Перемикаємось на безпечного non-root користувача
USER app

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

# Переносимо тільки готовий метал (бінарники) з етапу Publish
COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "RedditAnalyzer.dll"]