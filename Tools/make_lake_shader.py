"""Writes Assets/Shaders/RainLake.shadergraph: the rain water graph from HDRP's own samples with Rings.hlsl in place of its droplet texture.
Run again after an HDRP upgrade."""
import glob, json, uuid

P = glob.glob('Library/PackageCache/com.unity.render-pipelines.high-definition@*/Samples~/WaterSamples/Materials/Rain/Graphs/')[0]
RINGS = '5b0e6f2d9c7a4e1fb3a86d1c20f4e7a9'  # guid in Assets/Shaders/Rings.hlsl.meta

def read(path):
    text, at, found = open(path).read(), 0, []
    while at < len(text):
        while at < len(text) and text[at].isspace(): at += 1
        if at < len(text):
            thing, at = json.JSONDecoder().raw_decode(text, at)
            found.append(thing)
    return found

def kind(x): return x['m_Type'].split('.')[-1]

things = read(P + 'RainOcean.shadergraph')
graph, by = things[0], {x['m_ObjectId']: x for x in things}
old = next(x for x in things if kind(x) == 'SubGraphNode')
out = next(by[s['m_Id']] for s in old['m_Slots'] if by[s['m_Id']]['m_SlotType'] == 1)
gone = {x['m_ObjectId'] for x in things if kind(x) == 'PropertyNode'} | {p['m_Id'] for p in graph['m_Properties']} | {s['m_Id'] for s in old['m_Slots']} - {out['m_ObjectId']}
gone |= {s['m_Id'] for x in things if kind(x) == 'PropertyNode' for s in x['m_Slots']}

inner = read(P + 'RainNormal.shadersubgraph')
place = next(x for x in inner if kind(x) == 'PositionNode')
spot = next(x for x in inner if x['m_ObjectId'] == place['m_Slots'][0]['m_Id'])
assert place['m_Space'] == 4  # absolute world
place['m_Group'] = {'m_Id': ''}
into = dict(out, m_ObjectId=uuid.uuid5(uuid.NAMESPACE_DNS, 'rings').hex, m_Id=0, m_DisplayName='P', m_ShaderOutputName='P', m_SlotType=0)
out.update(m_DisplayName='N', m_ShaderOutputName='N')
node = {k: v for k, v in old.items() if k in ('m_ObjectId', 'm_Group', 'm_DrawState', 'synonyms', 'm_Precision', 'm_PreviewExpanded', 'm_DismissedVersion', 'm_PreviewMode', 'm_CustomColors')}
node = {'m_SGVersion': 1, 'm_Type': 'UnityEditor.ShaderGraph.CustomFunctionNode', **node, 'm_Name': 'Rings (Custom Function)', 'm_Slots': [{'m_Id': into['m_ObjectId']}, {'m_Id': out['m_ObjectId']}],
        'm_SourceType': 0, 'm_FunctionName': 'Rings', 'm_FunctionSource': RINGS, 'm_FunctionBody': ''}

graph['m_Properties'] = []
for x in things:
    if kind(x) == 'CategoryData': x['m_ChildObjectList'] = []
graph['m_Nodes'] = [n for n in graph['m_Nodes'] if n['m_Id'] not in gone] + [{'m_Id': place['m_ObjectId']}]
graph['m_Edges'] = [e for e in graph['m_Edges'] if e['m_OutputSlot']['m_Node']['m_Id'] not in gone]
graph['m_Edges'].append({'m_OutputSlot': {'m_Node': {'m_Id': place['m_ObjectId']}, 'm_SlotId': spot['m_Id']}, 'm_InputSlot': {'m_Node': {'m_Id': node['m_ObjectId']}, 'm_SlotId': 0}})
graph['m_Path'] = 'WildCamping'
kept = [node if x is old else x for x in things if x['m_ObjectId'] not in gone] + [place, spot, into]
open('Assets/Shaders/RainLake.shadergraph', 'w').write('\n\n'.join(json.dumps(x, indent=4) for x in kept) + '\n')
print('things:', len(kept))
