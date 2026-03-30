#!/bin/bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

GRAFANA="http://10.42.0.9:3000"
AUTH="admin:admin123"
PROM="$GRAFANA/api/datasources/proxy/1/api/v1"

echo "=== DETAILED LABEL VALUES ==="
echo "--- Controllers ---"
curl -s -u $AUTH "$PROM/label/controller/values" | python3 -c "import sys,json;d=json.load(sys.stdin);[print(f'  {v}') for v in d.get('data',[])]"

echo "--- Actions ---"
curl -s -u $AUTH "$PROM/label/action/values" | python3 -c "import sys,json;d=json.load(sys.stdin);[print(f'  {v}') for v in d.get('data',[])]"

echo "--- Codes ---"
curl -s -u $AUTH "$PROM/label/code/values" | python3 -c "import sys,json;d=json.load(sys.stdin);[print(f'  {v}') for v in d.get('data',[])]"

echo "--- Methods ---"
curl -s -u $AUTH "$PROM/label/method/values" | python3 -c "import sys,json;d=json.load(sys.stdin);[print(f'  {v}') for v in d.get('data',[])]"

echo "--- Jobs ---"
curl -s -u $AUTH "$PROM/label/job/values" | python3 -c "import sys,json;d=json.load(sys.stdin);[print(f'  {v}') for v in d.get('data',[])]"

echo ""
echo "=== SAMPLE: Top Endpoints by Request Count ==="
curl -s -u $AUTH "$PROM/query?query=topk(15,sum by (controller,action,method)(http_request_duration_seconds_count))" | python3 -c "
import sys, json
d = json.load(sys.stdin)
results = d.get('data', {}).get('result', [])
print(f'Top endpoints ({len(results)}):')
for r in results:
    m = r['metric']
    ctrl = m.get('controller','')
    act = m.get('action','')
    method = m.get('method','')
    val = r['value'][1]
    print(f'  {method:6s} {ctrl}/{act} -> {val} requests')
"

echo ""
echo "=== SAMPLE: Error Distribution ==="
curl -s -u $AUTH "$PROM/query?query=sum by (code)(http_request_duration_seconds_count)" | python3 -c "
import sys, json
d = json.load(sys.stdin)
results = d.get('data', {}).get('result', [])
print('HTTP Status Distribution:')
for r in results:
    code = r['metric'].get('code','?')
    val = r['value'][1]
    print(f'  HTTP {code}: {val} requests')
"

echo ""
echo "=== GRAFANA POD IP (current) ==="
kubectl get pod -n monitoring -l app.kubernetes.io/name=grafana -o jsonpath='{.items[0].status.podIP}'
echo ""
