# 실행: ruby tests/smoke_test.rb
$LOAD_PATH.unshift(File.dirname(__FILE__))
require "rgss_stub"
Dir[File.join(File.dirname(__FILE__), "..", "scripts", "*.rb")].sort.each { |f| load f }

def reset_world
  $game_system = Game_System.new
  $game_temp = Game_Temp.new
  $game_party = Game_Party.new
  $game_map = Game_Map.new
  $game_map.map_id = 1
  $game_variables = Hash.new(0)
  $game_player = Game_Player.new
  $data_system = SysData.new(nil, nil, nil, nil, nil, nil, Words.new("G"))
  $data_items = []
  $data_items[1] = RPG::Item.new("상처약")
  $data_items[33] = RPG::Item.new("포획구")
  $data_items[35] = RPG::Item.new("마스터구")
end

fails = 0
check = lambda do |cond, name|
  if cond then puts "  ok   #{name}" else puts "  FAIL #{name}"; fails += 1 end
end

puts "[데이터 검증]"
MonData::SPECIES.each do |id, s|
  s[:moves].each { |lv, m| check.call(MonData::MOVES.key?(m), "#{id} 기술 #{m}") }
  check.call(MonData::SPECIES.key?(s[:evo][1]), "#{id} 진화 대상") if s[:evo]
  check.call(MonData::DEX_ORDER.include?(id), "#{id} 도감 등록")
end
MonConfig::ENCOUNTERS.each_value { |t| t.each { |e| check.call(MonData::SPECIES.key?(e[0]), "출현표 #{e[0]}") } }
MonConfig::STARTERS.each { |s| check.call(MonData::SPECIES.key?(s), "스타팅 #{s}") }

puts "[조사]"
check.call(MonData.josa("화룡이", "이", "가") == "화룡이가", "화룡이가")
check.call(MonData.josa("물꼬미", "을", "를") == "물꼬미를", "물꼬미를")
check.call(MonData.josa("크림슨", "은", "는") == "크림슨은", "크림슨은")
check.call(MonData.josa("하늘", "으로", "로") == "하늘로", "ㄹ받침 → 로")

puts "[상성]"
check.call(MonData.effectiveness(MonData::FIRE, [MonData::GRASS]) == 2.0, "불→풀 2배")
check.call(MonData.effectiveness(MonData::ELECTRIC, [MonData::GRASS, MonData::GROUND]) == 0.0, "전기→풀/땅 0배")

puts "[몬스터 / 레벨업]"
reset_world
m = Game_Monster.new(:HWAROONG, 5)
check.call(m.moves.size <= 4 && m.moves.size > 0, "기본 기술 #{m.moves.map { |x| x.name }.join(',')}")
m.gain_exp(MonData.exp_for(16) - m.exp)
check.call(m.level == 16, "레벨 16 도달")
check.call(m.evolution_target == :HWARYONG, "진화 대상 판정")
m.evolve!(:HWARYONG)
check.call(m.name == "화염룡", "진화 후 이름")

puts "[야생 전투 시뮬레이션 x30]"
results = Hash.new(0)
30.times do
  reset_world
  Mon.give(:SSAKDOL, 12)
  Mon.give(:JJIKJWI, 8)
  Mon.wild(:JJIRIBEOL, 10)
  call = $game_temp.mon_call; $game_temp.mon_call = nil
  Scene_MonBattle.new(call[1]).main
  results[$game_variables[MonConfig::RESULT_VARIABLE]] += 1
end
puts "  결과 분포(1승 2패 3도주 4포획): #{results.inspect}"
check.call(results.keys.all? { |k| [1, 2].include?(k) }, "결과 코드 정상")

puts "[트레이너 연전 + 포획 불가]"
reset_world
Mon.give(:HWAROONG, 30)
exp0 = $game_party.monsters[0].exp
$game_party.gain_item(33, 3)
Mon.trainer("소년 민수", [[:JJIKJWI, 4], [:SAEBYEOK, 5], [:DOLMENGI, 5]], 300)
call = $game_temp.mon_call; $game_temp.mon_call = nil
Scene_MonBattle.new(call[1]).main
check.call($game_variables[1] == 1, "트레이너 승리")
check.call($game_party.gold == 300, "상금 300")
check.call($game_party.monsters[0].exp > exp0, "경험치 획득 +#{$game_party.monsters[0].exp - exp0}")

puts "[포획: 마스터구]"
reset_world
Mon.give(:HWAROONG, 5)
$game_party.gain_item(35, 1)
Mon.wild(:CRIMSON, 40)
call = $game_temp.mon_call; $game_temp.mon_call = nil
# 메뉴: 아래(가방) 선택은 스텁 커서가 없으므로 직접 throw_ball 호출
sc = Scene_MonBattle.new(call[1])
sc.instance_eval do
  @enemy = @enemies[0]; @actor = $game_party.first_able_monster; @participants = [@actor]; @leveled = []
  @actor_stage = [0, 0]; @enemy_stage = [0, 0]; @escape_tries = 0
  create_all
  throw_ball(35)
end
check.call(sc.instance_variable_get(:@result) == :catch, "포획 성공")
check.call(Mon.has?(:CRIMSON), "파티에 추가")

puts "[레벨업 진화]"
reset_world
Mon.give(:MULKKOMI, 15)
mon = $game_party.monsters[0]
mon.exp = MonData.exp_for(16) - 1
mon.replace_move(0, :STREAM)   # 스텁 입력은 항상 첫 기술을 고름
Mon.wild(:JJIKJWI, 3)
call = $game_temp.mon_call; $game_temp.mon_call = nil
Scene_MonBattle.new(call[1]).main
check.call(mon.species == :NEOULKKORI, "전투 후 진화 (#{mon.name} Lv#{mon.level})")

puts "[전멸 → 회복 지점 이동]"
reset_world
Mon.give(:JJIKJWI, 2)
$game_party.gain_gold(1000)
Mon.wild(:CRIMSON, 50)
call = $game_temp.mon_call; $game_temp.mon_call = nil
Scene_MonBattle.new(call[1]).main
check.call($game_variables[1] == 2, "패배 결과")
check.call($game_temp.player_transferring == true, "전멸 이동")
check.call($game_party.monsters[0].hp == $game_party.monsters[0].maxhp, "전원 회복")
check.call($game_party.gold == 500, "소지금 절반")

puts "[기술 4개일 때 새 기술 → 교체]"
reset_world
Mon.give(:HWAROONG, 21)
mon = $game_party.monsters[0]
mon.learn_move(:SNARL)
mon.replace_move(0, :FLAME_FANG)
check.call(mon.moves.size == 4, "기술 4개 (#{mon.moves.map { |x| x.name }.join(',')})")
mon.exp = MonData.exp_for(22) - 1
Mon.wild(:JJIKJWI, 3)
call = $game_temp.mon_call; $game_temp.mon_call = nil
Scene_MonBattle.new(call[1]).main
check.call(mon.has_move?(:FOCUS) && mon.moves.size == 4, "투지 습득 (#{mon.moves.map { |x| x.name }.join(',')})")

puts "[화면들 열고 닫기]"
reset_world
Mon.give(:HWAROONG, 5); Mon.give(:JJIKJWI, 3)
Input.script = [Input::C, Input::DOWN, Input::C, Input::B]
($scene = Scene_MonParty.new).main
check.call($scene.is_a?(Scene_Map), "파티 화면")
Input.script = [Input::DOWN, Input::C, Input::C, Input::B]
($scene = Scene_MonPC.new).main
check.call($game_party.mon_box.size == 1, "PC 맡기기")
Input.script = [Input::C, Input::C, Input::B]
($scene = Scene_MonPC.new).main
check.call($game_party.mon_box.size == 0 && $game_party.monsters.size == 2, "PC 꺼내기")
reset_world
Input.script = [Input::RIGHT, Input::C, Input::C]
($scene = Scene_MonStarter.new).main
check.call(Mon.has?(:MULKKOMI) && $game_variables[2] == 2, "스타팅 선택 (물꼬미, 변수=2)")
Input.script = [Input::B]
($scene = Scene_MonDex.new).main
check.call($scene.is_a?(Scene_Map), "도감")
Input.script = []

puts "[조우]"
reset_world
Mon.give(:HWAROONG, 5)
n = 0
1000.times { $game_player.increase_steps; n += 1 if $game_temp.mon_call; $game_temp.mon_call = nil }
check.call(n > 50 && n < 160, "1000걸음 중 #{n}회 조우")

puts
puts(fails == 0 ? "모든 테스트 통과" : "실패 #{fails}건")
exit(fails == 0 ? 0 : 1)
