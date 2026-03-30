#!/bin/bash
export KUBECONFIG=/etc/rancher/k3s/k3s.yaml

echo "=== CHECKING KUBE METRICS ==="
curl -s -u admin:admin123 "http://10.42.0.9:3000/api/datasources/proxy/1/api/v1/label/__name__/values" | python3 -c "
import sys, json
d = json.load(sys.stdin)
names = d.get('data', [])
relevant = [n for n in names if any(k in n for k in ['kube_pod', 'container_cpu', 'container_memory', 'kube_deployment', 'container_network', 'node_', 'kubelet'])]
print(f'Total metrics: {len(names)}')
print(f'Kubernetes relevant ({len(relevant)}):')
for m in sorted(relevant):
    print(f'  {m}')
"

echo ""
echo "=== SAMPLE QUERY: Pod CPU ==="
curl -s -u admin:admin123 "http://10.42.0.9:3000/api/datasources/proxy/1/api/v1/query?query=sum(rate(container_cpu_usage_seconds_total\{namespace=\"hr-system\"\}[5m]))by(pod)" | python3 -c "
import sys, json
d = json.load(sys.stdin)
results = d.get('data', {}).get('result', [])
print(f'CPU results: {len(results)}')
for r in results[:10]:
    pod = r['metric'].get('pod', '?')
    val = r['value'][1]
    print(f'  {pod}: {float(val):.4f} cores')
"

echo ""
echo "=== SAMPLE QUERY: Pod Memory ==="
curl -s -u admin:admin123 "http://10.42.0.9:3000/api/datasources/proxy/1/api/v1/query?query=sum(container_memory_working_set_bytes\{namespace=\"hr-system\"\})by(pod)" | python3 -c "
import sys, json
d = json.load(sys.stdin)
results = d.get('data', {}).get('result', [])
print(f'Memory results: {len(results)}')
for r in results[:10]:
    pod = r['metric'].get('pod', '?')
    val = float(r['value'][1])
    print(f'  {pod}: {val/1024/1024:.1f} MB')
"
