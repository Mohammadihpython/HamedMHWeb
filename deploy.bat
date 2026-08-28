@echo off
echo -cleaning old database...
del /q .\publish\App_Data\*.db 2>nul
del /q .\publish\App_Data\*.db-shm 2>nul
del /q .\publish\App_Data\*.db-wal 2>nul

echo -publishing project...
dotnet publish src/PersonalSite/PersonalSite.csproj -c Release -o ./publish --self-contained false

echo Building Docker image...
docker build -t personal-site .

echo Done! Run with:
echo   docker run -d -p 8080:8080 -v personal-site-data:/app/App_Data --name mysite personal-site
