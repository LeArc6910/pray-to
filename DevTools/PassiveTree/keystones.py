# Most keystones a character can hold with N points (connected from the start), exactly, as an integer programme
# (single-commodity flow keeps the taken points in one piece). Docs/PassiveTreeP1c.md.
# pip install scipy; python3 DevTools/PassiveTree/keystones.py Assets/_Project/Data/Classes/passives.csv 49,59
import csv, sys, collections
import numpy as np
from scipy.optimize import milp, LinearConstraint, Bounds
from scipy.sparse import lil_matrix

def load(path):
    rows = [r for r in csv.reader(open(path, encoding='utf-8')) if r and not r[0].startswith('#')][1:]
    adj, kind = collections.defaultdict(set), {}
    for r in rows:
        kind[r[0]] = r[6]
        for l in filter(None, r[4].split('|')):
            adj[r[0]].add(l); adj[l].add(r[0])
    return adj, kind

def most(adj, kind, budget, bridges=True):
    V = [v for v in kind if bridges or not v.startswith('br_')]
    at = {v: i for i, v in enumerate(V)}
    arcs = [(u, v) for u in V for v in adj[u] if v in at]
    n, m = len(V), len(arcs)
    c = np.zeros(n + m)
    for v in V:
        if kind[v] == 'keystone': c[at[v]] = -1
    A = lil_matrix((n + 1 + 2 * m, n + m)); lo, hi, r = [], [], 0
    into, out = collections.defaultdict(list), collections.defaultdict(list)
    for k, (a, b) in enumerate(arcs): out[a].append(k); into[b].append(k)
    for v in V:   # every taken point but the start uses one unit of the flow
        if v == 'start': continue
        A[r, at[v]] = -1
        for k in into[v]: A[r, n + k] += 1
        for k in out[v]: A[r, n + k] -= 1
        lo.append(0); hi.append(0); r += 1
    for v in V:
        if v != 'start': A[r, at[v]] = 1
    lo.append(0); hi.append(budget); r += 1
    for k, (a, b) in enumerate(arcs):   # flow only between taken points
        A[r, n + k] = 1; A[r, at[b]] = -budget; lo.append(-np.inf); hi.append(0); r += 1
        A[r, n + k] = 1; A[r, at[a]] = -budget; lo.append(-np.inf); hi.append(0); r += 1
    lb = np.zeros(n + m); lb[at['start']] = 1
    ub = np.r_[np.ones(n), np.full(m, budget)]
    res = milp(c, constraints=LinearConstraint(A.tocsr()[:r], lo, hi), integrality=np.r_[np.ones(n), np.zeros(m)], bounds=Bounds(lb, ub))
    return round(-res.fun), sorted(v for v in V if res.x[at[v]] > 0.5 and kind[v] == 'keystone')

if __name__ == '__main__':
    adj, kind = load(sys.argv[1])
    for budget in map(int, sys.argv[2].split(',')):
        k, which = most(adj, kind, budget)
        print(f'{budget}점: 키스톤 {k} (다리 없이 {most(adj, kind, budget, False)[0]})  {" ".join(which)}')
