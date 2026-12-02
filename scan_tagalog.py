import os, re, json

# Strong Tagalog markers with word boundaries - words unlikely to appear in English
# Use regex with word boundaries
tagalog_patterns = [
    r'\bhindi\b', r'\bwalang\b', r'\bmatagumpay\b', r'\bnakuha\b', r'\bimpormasyon\b',
    r'\bhabang\b', r'\bkinukuha\b', r'\blitrato\b', r'\bpaalala\b', r'\bilagay\b',
    r'\bkailangan\b', r'\btinitingnan\b', r'\bkapareho\b', r'\bkumpirmahin\b',
    r'\btagumpay\b', r'\bmabasa\b', r'\bpetsa\b', r'\bmabuksan\b', r'\bnaidagdag\b',
    r'\bnai-save\b', r'\bna-save\b', r'\bi-save\b', r'\bprodukto\b', r'\bnakita\b',
    r'\bhinanap\b', r'\binilagay\b', r'\bawtomatikong\b', r'\bna-update\b',
    r'\bbuksan\b', r'\bmuna\b', r'\bpumili\b', r'\bkinakailangan\b',
    r'\bnaitala\b', r'\bdeskripsyon\b', r'\bdami\b', r'\bmga\b', r'\bang\b',
    r'\bay\b', r'\bng\b', r'\bsa\b', r'\bna\b', r'\bat\b', r'\bmay\b',
    r'\bito\b', r'\biyan\b', r'\bmo\b', r'\bko\b', r'\bsiya\b', r'\bkami\b',
    r'\btayo\b', r'\bkayo\b', r'\bsila\b', r'\bpara\b', r'\bdahil\b', r'\bkung\b',
    r'\bkapag\b', r'\bngunit\b', r'\bpero\b', r'\bgayunpaman\b', r'\bsamantala\b',
    r'\bpagkatapos\b', r'\bbago\b', r'\bmatapos\b', r'\bmula\b', r'\bhanggang\b',
    r'\bgaya\b', r'\btulad\b', r'\bparang\b', r'\btila\b', r'\bmaging\b',
    r'\bnaging\b', r'\bmagiging\b', r'\bnagiging\b', r'\bdin\b', r'\brin\b',
    r'\bnaman\b', r'\bdaw\b', r'\braw\b', r'\bpala\b', r'\bnga\b', r'\blamang\b',
    r'\blang\b', r'\bkasi\b', r'\bsapagkat\b', r'\bsubalit\b', r'\bdatapwat\b',
    r'\bgayon\b', r'\bgayunman\b', r'\bsamakatuwid\b', r'\bkaya\b', r'\bnoon\b',
    r'\bngayon\b', r'\bbukas\b', r'\bkahapon\b', r'\bmamaya\b', r'\bkanina\b',
    r'\bdito\b', r'\bdiyan\b', r'\bdoon\b', r'\brito\b', r'\briyan\b', r'\broon\b',
    r'\bganito\b', r'\bganyan\b', r'\bgano\b', r'\bgaano\b', r'\bilan\b',
    r'\bsino\b', r'\bano\b', r'\balin\b', r'\bsaan\b', r'\bkailan\b', r'\bbakit\b',
    r'\bpaano\b', r'\bkumusta\b', r'\bmabuti\b', r'\bmasama\b', r'\bmaganda\b',
    r'\bpangit\b', r'\bmalaki\b', r'\bmaliit\b', r'\bmataas\b', r'\bmababa\b',
    r'\bmahaba\b', r'\bmaikli\b', r'\bmalapad\b', r'\bmakitid\b', r'\bmabigat\b',
    r'\bmagaan\b', r'\bmainit\b', r'\bmalamig\b', r'\bmabilis\b', r'\bmabagal\b',
    r'\bmaaga\b', r'\bhuli\b', r'\btama\b', r'\bmali\b', r'\btotoo\b', r'\bhuwad\b',
    r'\bpeke\b', r'\bligtas\b', r'\bmapanganib\b', r'\bmalinis\b', r'\bmarumi\b',
    r'\bluma\b', r'\bsariwa\b', r'\bbata\b', r'\bmatanda\b', r'\bmayaman\b',
    r'\bmahirap\b', r'\bmasaya\b', r'\bmalungkot\b', r'\bgalit\b', r'\btakot\b',
    r'\bpagod\b', r'\bgutom\b', r'\buhaw\b', r'\bantok\b', r'\bsakit\b',
    r'\bginhawa\b', r'\bhirap\b', r'\bsigurado\b', r'\bsiguro\b', r'\bbaka\b',
    r'\bmarahil\b', r'\bwaring\b', r'\bwari\b', r'\bakala\b', r'\btingin\b',
    r'\bsabi\b', r'\bsinabi\b', r'\bsinasabi\b', r'\bsasabihin\b', r'\bsabihin\b',
    r'\bsabihan\b', r'\bnagsabi\b', r'\bnagsasabi\b', r'\bmagsasabi\b',
    r'\bpaalam\b', r'\balam\b', r'\bnalaman\b', r'\bnalalaman\b', r'\bmalalaman\b',
    r'\bmalaman\b', r'\bipinaalam\b', r'\bipinapaalam\b', r'\bipapaalam\b',
    r'\bipaalam\b', r'\binaalam\b', r'\bpangalan\b', r'\bpo\b', r'\bnang\b',
    r'\bba\b', r'\btalaga\b', r'\bnai-save na\b', r'\bwala pang\b',
    r'\bwalang laman\b', r'\bhindi mabasa\b', r'\bhindi mabuksan\b',
    r'\bhindi makita\b', r'\bhindi na-save\b', r'\berror habang\b',
    r'\binfo mula\b', r'\bna-save nang\b', r'\bnaitala nang\b',
    r'\bmatagumpay na\b', r'\bnai-save nang\b', r'\bnakuhang\b',
    r'\bimpormasyon para\b', r'\bhabang kinukuha\b', r'\bhabang tinitingnan\b',
    r'\bkung may kapareho\b', r'\bmula sa\b', r'\bbago pumili\b',
    r'\bbago mag-save\b', r'\bmuna ang\b', r'\bwalang nakuhang\b',
    r'\bwalang produkto\b', r'\bwalang account\b', r'\bwalang branch\b',
    r'\bwalang record\b', r'\bwalang data\b', r'\bwalang nahanap\b',
    r'\bhindi nakita\b', r'\bhindi makapag\b', r'\bnai-save na\b',
    r'\bna-save na\b', r'\bprodukto hindi\b', r'\bwala pang produkto\b',
    r'\bnai-save na\b', r'\bawtomatikong na-update\b', r'\bbuksan muna\b',
    r'\bbago pumili\b', r'\bilagay ang\b', r'\bkailangan\b', r'\bpaalala\b',
    r'\btagumpay\b', r'\bkumpirmahin\b', r'\bkinakailangan\b',
    r'\bmaling halaga\b', r'\bcash deposit naitala\b', r'\bnaitala nang matagumpay\b',
    r'\bnai-save nang matagumpay\b', r'\bna-save nang matagumpay\b',
    r'\bmatagumpay na nakuha\b', r'\bnakuha ang mga\b', r'\bimpormasyon para sa\b',
    r'\bhindi makita ang impormasyon\b', r'\berror habang kinukuha\b',
    r'\berror habang tinitingnan\b', r'\bhindi mabuksan ang litrato\b',
    r'\binfo mula sa vendor\b', r'\bwalang nakuhang account\b',
    r'\bwalang nakuhang branch\b', r'\bhindi makapag-save\b',
    r'\bilagay ang barcode\b', r'\bilagay ang deskripsyon\b',
    r'\bilagay ang dami\b', r'\bi-save ang produkto\b',
    r'\bna-save nang matagumpay\b', r'\bhindi na-save\b',
    r'\bhindi mabasa ang petsa\b', r'\bhindi mabuksan\b',
    r'\bnaidagdag at nai-save\b', r'\bprodukto hindi nakita\b',
    r'\bhinanap\b', r'\bwala pang produkto\b', r'\bnai-save na\b',
    r'\bawtomatikong na-update\b', r'\bbuksan muna\b', r'\bbago pumili\b',
    r'\bilagay ang buong pangalan\b', r'\bilagay ang tamang halaga\b',
    r'\bcash deposit naitala\b', r'\bwalang laman\b', r'\bnai-save\b',
    r'\bna-save\b', r'\bi-save\b', r'\bkumpirmahin\b', r'\bkailangan\b',
    r'\bpaalala\b', r'\btagumpay\b', r'\bkinakailangan\b', r'\bmaling halaga\b',
    r'\bnaitala\b', r'\bmatagumpay\b', r'\bdeskripsyon\b', r'\bprodukto\b',
    r'\bnakita\b', r'\bhinanap\b', r'\binilagay\b', r'\bawtomatikong\b',
    r'\bna-update\b', r'\bbuksan\b', r'\bpumili\b', r'\bdami\b', r'\bpangalan\b',
    r'\bhalaga\b', r'\bmas mataas\b', r'\bnakuhang\b', r'\bmga id\b',
    r'\bimpormasyon\b', r'\blitrato\b', r'\bpetsa\b', r'\bmabasa\b',
    r'\bmabuksan\b', r'\bnaidagdag\b', r'\btinitingnan\b', r'\bkapareho\b',
    r'\bkinukuha\b', r'\bhabang\b', r'\bnakuha\b', r'\bwalang\b', r'\bhindi\b',
    r'\bmga\b', r'\bang\b', r'\bay\b', r'\bng\b', r'\bsa\b', r'\bna\b',
    r'\bat\b', r'\bmay\b', r'\bito\b', r'\biyan\b', r'\bmo\b', r'\bko\b',
    r'\bsiya\b', r'\bkami\b', r'\btayo\b', r'\bkayo\b', r'\bsila\b',
    r'\bpara\b', r'\bdahil\b', r'\bkung\b', r'\bkapag\b', r'\bpero\b',
    r'\bbago\b', r'\bmula\b', r'\bhanggang\b', r'\bgaya\b', r'\btulad\b',
    r'\bparang\b', r'\btila\b', r'\bdin\b', r'\brin\b', r'\bnaman\b',
    r'\bdaw\b', r'\braw\b', r'\bpala\b', r'\bnga\b', r'\blang\b',
    r'\bkasi\b', r'\bkaya\b', r'\bsiguro\b', r'\bbaka\b', r'\bmarahil\b',
    r'\bsigurado\b', r'\btalaga\b', r'\bpo\b', r'\bnang\b', r'\bba\b',
    r'\bnoon\b', r'\bngayon\b', r'\bbukas\b', r'\bkahapon\b', r'\bmamaya\b',
    r'\bkanina\b', r'\bdito\b', r'\bdiyan\b', r'\bdoon\b', r'\brito\b',
    r'\briyan\b', r'\broon\b', r'\bganito\b', r'\bganyan\b', r'\bgano\b',
    r'\bgaano\b', r'\bilan\b', r'\bsino\b', r'\bano\b', r'\balin\b',
    r'\bsaan\b', r'\bkailan\b', r'\bbakit\b', r'\bpaano\b', r'\bkumusta\b',
    r'\bmabuti\b', r'\bmasama\b', r'\bmaganda\b', r'\bpangit\b', r'\bmalaki\b',
    r'\bmaliit\b', r'\bmataas\b', r'\bmababa\b', r'\bmahaba\b', r'\bmaikli\b',
    r'\bmalapad\b', r'\bmakitid\b', r'\bmabigat\b', r'\bmagaan\b', r'\bmainit\b',
    r'\bmalamig\b', r'\bmabilis\b', r'\bmabagal\b', r'\bmaaga\b', r'\bhuli\b',
    r'\btama\b', r'\bmali\b', r'\btotoo\b', r'\bhuwad\b', r'\bpeke\b',
    r'\bligtas\b', r'\bmapanganib\b', r'\bmalinis\b', r'\bmarumi\b', r'\bluma\b',
    r'\bsariwa\b', r'\bbata\b', r'\bmatanda\b', r'\bmayaman\b', r'\bmahirap\b',
    r'\bmasaya\b', r'\bmalungkot\b', r'\bgalit\b', r'\btakot\b', r'\bpagod\b',
    r'\bgutom\b', r'\buhaw\b', r'\bantok\b', r'\bsakit\b', r'\bginhawa\b',
    r'\bhirap\b', r'\bsigurado\b', r'\bsiguro\b', r'\bbaka\b', r'\bmarahil\b',
    r'\bwaring\b', r'\bwari\b', r'\bakala\b', r'\btingin\b', r'\bsabi\b',
    r'\bsinabi\b', r'\bsinasabi\b', r'\bsasabihin\b', r'\bsabihin\b',
    r'\bsabihan\b', r'\bnagsabi\b', r'\bnagsasabi\b', r'\bmagsasabi\b',
    r'\bpaalam\b', r'\balam\b', r'\bnalaman\b', r'\bnalalaman\b', r'\bmalalaman\b',
    r'\bmalaman\b', r'\bipinaalam\b', r'\bipinapaalam\b', r'\bipapaalam\b',
    r'\bipaalam\b', r'\binaalam\b', r'\bpangalan\b'
]

# Deduplicate
tagalog_patterns = list(set(tagalog_patterns))
combined = re.compile('|'.join(tagalog_patterns), re.IGNORECASE)

results = {}
for root, dirs, files in os.walk('.'):
    dirs[:] = [d for d in dirs if d not in ('bin','obj','packages','.git','.freebuff','Supabase')]
    for f in files:
        if f.endswith('.vb'):
            path = os.path.join(root, f)
            try:
                with open(path, 'r', encoding='utf-8', errors='ignore') as fh:
                    content = fh.read()
                # Find all quoted strings
                strings = re.findall(r'"([^"\\]*(?:\\.[^"\\]*)*)"', content)
                for s in strings:
                    if len(s.strip()) < 3:
                        continue
                    if combined.search(s):
                        if path not in results:
                            results[path] = set()
                        results[path].add(s)
            except Exception as e:
                pass

total = 0
for path, strings in sorted(results.items()):
    print(f'=== {path} ({len(strings)} strings) ===')
    for s in sorted(strings):
        print(f'  {repr(s)}')
        total += 1
    print()
print(f'TOTAL: {total} Tagalog strings across {len(results)} files')

with open('tagalog_strings.json', 'w', encoding='utf-8') as f:
    json.dump({k: sorted(list(v)) for k, v in results.items()}, f, ensure_ascii=False, indent=2)
