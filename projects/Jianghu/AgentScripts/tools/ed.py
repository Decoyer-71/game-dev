# -*- coding: utf-8 -*-
# 글자 그대로 바꾸기. 꼭 한 번 나오는 글만 바꾼다: from ed import edit; edit(파일, [(옛 글, 새 글), ...])
import io
def edit(p,pairs):
    s=io.open(p,encoding="utf-8").read()
    for a,b in pairs:
        assert s.count(a)==1,(p,a[:80],s.count(a)); s=s.replace(a,b)
    io.open(p,"w",encoding="utf-8",newline="\n").write(s)
