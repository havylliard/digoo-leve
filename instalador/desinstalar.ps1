# Digoo - by @Havylliard (8bits.tec.br)
# Remove o leitor leve: para o processo, apaga a tarefa agendada e a pasta C:\DigooLeve.
# Execute como administrador. Nao reativa o aplicativo original na inicializacao;
# o que foi removido esta registrado em C:\DigooLeve\backup-inicializacao.txt (copie antes, se quiser).

Stop-ScheduledTask -TaskName DigooLeve -ErrorAction SilentlyContinue
Stop-Process -Name DigooLeve -Force -ErrorAction SilentlyContinue
Unregister-ScheduledTask -TaskName DigooLeve -Confirm:$false -ErrorAction SilentlyContinue
Start-Sleep -Seconds 1
Remove-Item 'C:\DigooLeve' -Recurse -Force -ErrorAction SilentlyContinue
Write-Host 'DigooLeve removido.'
