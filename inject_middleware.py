import os
import glob

files = glob.glob('/mnt/c/BackendMimariTasarim/src/**/*.cs', recursive=True)
program_files = [f for f in files if f.endswith('Program.cs')]

for pf in program_files:
    with open(pf, 'r', encoding='utf-8-sig') as f:
        content = f.read()
    
    modified = False
    if 'app.UseHttpMetrics();' in content:
        content = content.replace('app.UseHttpMetrics();', 'app.UseCustomMonitoring();')
        modified = True
    
    if modified and 'using HR.Shared.Infrastructure.Services.Monitoring;' not in content:
        if 'using Prometheus;' in content:
            content = content.replace('using Prometheus;', 'using Prometheus;\nusing HR.Shared.Infrastructure.Services.Monitoring;')
        else:
            content = 'using HR.Shared.Infrastructure.Services.Monitoring;\n' + content
            
    if modified:
        with open(pf, 'w', encoding='utf-8-sig') as f:
            f.write(content)
        print(f'Updated {pf}')
