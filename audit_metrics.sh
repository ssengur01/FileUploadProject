#!/bin/bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

GRAFANA="http://10.42.0.9:3000"
AUTH="admin:admin123"
PROM="$GRAFANA/api/datasources/proxy/1/api/v1"

echo "=== 1. ALL HTTP-RELATED METRICS ==="
curl -s -u $AUTH "$PROM/label/__name__/values" | python3 -c "
import sys, json
d = json.load(sys.stdin)
names = d.get('data', [])
http = [n for n in names if 'http' in n.lower()]
print(f'HTTP metrics ({len(http)}):')
for m in sorted(http):
    print(f'  {m}')
"

echo ""
echo "=== 2. ALL PROCESS/DOTNET METRICS ==="
curl -s -u $AUTH "$PROM/label/__name__/values" | python3 -c "
import sys, json
d = json.load(sys.stdin)
names = d.get('data', [])
proc = [n for n in names if 'process_' in n or 'dotnet' in n]
print(f'Process/Dotnet metrics ({len(proc)}):')
for m in sorted(proc):
    print(f'  {m}')
"

echo ""
echo "=== 3. SAMPLE HTTP REQUEST DATA (with labels) ==="
curl -s -u $AUTH "$PROM/query?query=http_request_duration_seconds_count" | python3 -c "
import sys, json
d = json.load(sys.stdin)
results = d.get('data', {}).get('result', [])
print(f'http_request_duration_seconds_count results: {len(results)}')
for r in results[:5]:
    labels = r['metric']
    val = r['value'][1]
    print(f'  Labels: {labels}')
    print(f'  Value: {val}')
    print()
"

echo ""
echo "=== 4. SAMPLE http_requests_received_total ==="
curl -s -u $AUTH "$PROM/query?query=http_requests_received_total" | python3 -c "
import sys, json
d = json.load(sys.stdin)
results = d.get('data', {}).get('result', [])
print(f'http_requests_received_total results: {len(results)}')
for r in results[:5]:
    labels = r['metric']
    val = r['value'][1]
    print(f'  Labels: {labels}')
    print(f'  Value: {val}')
    print()
"

echo ""
echo "=== 5. CHECK LABELS ON HTTP METRICS ==="
curl -s -u $AUTH "$PROM/series?match[]=http_request_duration_seconds_count" | python3 -c "
import sys, json
d = json.load(sys.stdin)
series = d.get('data', [])
if series:
    print(f'Available labels: {list(series[0].keys())}')
    print(f'Total series: {len(series)}')
    for s in series[:3]:
        print(f'  Sample: {s}')
else:
    print('No http_request_duration_seconds_count series found')
"

echo ""
echo "=== 6. UNIQUE CONTROLLERS/ACTIONS ==="
curl -s -u $AUTH "$PROM/label/controller/values" | python3 -c "
import sys, json
d = json.load(sys.stdin)
vals = d.get('data', [])
print(f'Controllers: {vals}')
"
curl -s -u $AUTH "$PROM/label/action/values" | python3 -c "
import sys, json
d = json.load(sys.stdin)
vals = d.get('data', [])
print(f'Actions: {vals}')
"
curl -s -u $AUTH "$PROM/label/code/values" | python3 -c "
import sys, json
d = json.load(sys.stdin)
vals = d.get('data', [])
print(f'HTTP Status Codes: {vals}')
"
curl -s -u $AUTH "$PROM/label/method/values" | python3 -c "
import sys, json
d = json.load(sys.stdin)
vals = d.get('data', [])
print(f'HTTP Methods: {vals}')
"
