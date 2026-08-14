@echo off
REM run_one.cmd — 单个 walk sheet 生成（stdin 关闭版，规避 bug-174 挂起）。
REM 用法: run_one.cmd <prompt.txt> <out.log>
REM codex exec 的位置参 `-` = 从 stdin 读提示词；`< promptfile` 在 EOF 关闭 stdin。
setlocal
set "PROMPT=%~1"
set "LOG=%~2"
if "%HTTPS_PROXY%"=="" set "HTTPS_PROXY=http://10.8.136.209:3128"
if "%HTTP_PROXY%"==""  set "HTTP_PROXY=http://10.8.136.209:3128"
codex exec --skip-git-repo-check --sandbox workspace-write -C "D:\Projects\MHQT" - < "%PROMPT%" > "%LOG%" 2>&1
echo CODEX_EXIT=%errorlevel% >> "%LOG%"
endlocal
