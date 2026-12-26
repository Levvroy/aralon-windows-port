# war.py <level> <ancaman> [ulangan] : 5 kelas x (asli + 3 jalur) bertarung otomatis di dalam game, 10 proses sekaligus
import sys,subprocess as sp,glob,collections
L,T=sys.argv[1:3]; N=int(sys.argv[3]) if len(sys.argv)>3 else 4; C=['CC0_warrior','CC1_rogue','CC2_wizard','CC3_ranger','CC4_paladin']; J=[(f'g{i}{k}',c,x) for i,c in enumerate(C) for k,x in enumerate(('0','123'))]
SH='C:/Program Files/Git/bin/bash.exe'
for n,c,x in J:
    o=sp.run([SH,'tests/make.sh',n,f't6 war {c} {L} {T} {N*2 if x=="0" else N} {x}','480x300'],capture_output=True,text=True); 
    if 'error CS' in o.stdout+o.stderr: sys.exit(o.stdout)
print(sp.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','tests/par.ps1','-N',','.join(j[0] for j in J),'-Max','230'],capture_output=True,text=True).stdout.strip())
R=collections.defaultdict(dict)
for n,_,_ in J:
    for l in open(f'tests/run/{n}/diag/sweep.txt',encoding='utf8'):
        if 'GAGAL' in l: print(n,l.strip()[:300])
        if 'RAW' in l: q=l.split('RAW ')[1].split(); R[q[0]][int(q[2])]=list(map(float,q[4:]))
for c,d in R.items():
    if 0 not in d: print(c,'tanpa pembanding',d); continue
    f=lambda w:(w[4]/w[2])/max(1e-4,w[3]/w[2]); b=f(d[0]); s=[sum(d[k][i] for k in d if k) for i in range(7)]
    print(f'{c:8} Lv{L} T{T}: rata-rata {f(s)/b if len(d)>1 else 0:.2f}x asli | '+' '.join(f'jalur{k} {f(d[k])/b:.2f}' for k in sorted(d) if k)+f' | asli {d[0][2]/d[0][1]:.0f} dtk/-{100*d[0][3]/d[0][1]:.0f}% nyawa, build '+(f'{s[2]/s[1]:.0f} dtk/-{100*s[3]/s[1]:.0f}%, menang {s[0]:.0f}/{s[1]:.0f}' if len(d)>1 else ''))
