#==============================================================================
# ■ [몬스터 시스템 02] 몬스터 객체 / 파티 / 이벤트용 명령 (Mon)
#==============================================================================

#==============================================================================
# ■ Game_MonMove : 몬스터가 가진 기술 한 칸
#==============================================================================
class Game_MonMove
  attr_reader   :id
  attr_accessor :pp

  def initialize(id)
    @id = id
    @pp = max_pp
  end

  def data;    return MonData.move(@id);  end
  def name;    return data[:name];        end
  def type;    return data[:type];        end
  def power;   return data[:power];       end
  def acc;     return data[:acc];         end
  def max_pp;  return data[:pp];          end
  def effect;  return data[:effect];      end
end

#==============================================================================
# ■ Game_Monster : 몬스터 한 마리
#==============================================================================
class Game_Monster
  attr_reader   :species, :level, :iv, :moves
  attr_accessor :hp, :exp, :nickname

  def initialize(species, level)
    MonData.species(species)  # 존재 확인
    @species  = species
    @level    = [[level, 1].max, MonConfig::MAX_LEVEL].min
    @iv       = Array.new(4) { rand(16) }
    @exp      = MonData.exp_for(@level)
    @nickname = nil
    @moves    = []
    init_moves
    @hp = maxhp
  end

  def data;   return MonData.species(@species); end
  def name;   return (@nickname || data[:name]); end
  def types;  return data[:types];               end

  #--------------------------------------------------------------------------
  # 능력치
  #--------------------------------------------------------------------------
  def stat(i)
    base = data[:base][i]
    if i == 0
      return (base * 2 + @iv[0]) * @level / 100 + @level + 10
    end
    return (base * 2 + @iv[i]) * @level / 100 + 5
  end
  def maxhp;   return stat(0); end
  def attack;  return stat(1); end
  def defense; return stat(2); end
  def speed;   return stat(3); end

  def fainted?; return @hp <= 0; end

  #--------------------------------------------------------------------------
  # 기술
  #--------------------------------------------------------------------------
  def init_moves
    list = []
    for lv, mid in data[:moves]
      next if lv > @level
      list.delete(mid)
      list.push(mid)
    end
    list = list[-4, 4] if list.size > 4
    @moves = []
    for mid in list
      @moves.push(Game_MonMove.new(mid))
    end
  end

  def has_move?(id)
    for m in @moves
      return true if m.id == id
    end
    return false
  end

  # 빈칸이 있으면 배우고 true
  def learn_move(id)
    return true if has_move?(id)
    return false if @moves.size >= 4
    @moves.push(Game_MonMove.new(id))
    return true
  end

  def replace_move(index, id)
    @moves[index] = Game_MonMove.new(id)
  end

  def usable_moves
    return @moves.select { |m| m.pp > 0 }
  end

  # 해당 레벨에 새로 배우는 기술 목록
  def moves_at(level)
    result = []
    for lv, mid in data[:moves]
      result.push(mid) if lv == level
    end
    return result
  end

  #--------------------------------------------------------------------------
  # 경험치 / 레벨
  #--------------------------------------------------------------------------
  def next_exp
    return MonData.exp_for(@level + 1)
  end

  def can_level_up?
    return (@level < MonConfig::MAX_LEVEL and @exp >= next_exp)
  end

  # 레벨 1 업. 늘어난 최대 HP 만큼 현재 HP 도 증가
  def level_up!
    old = maxhp
    @level += 1
    @hp += maxhp - old unless fainted?
  end

  # 전투 밖에서 경험치 주기 (사탕 아이템 등). 새 기술은 빈칸이 있을 때만 배움
  def gain_exp(amount)
    @exp += amount
    while can_level_up?
      level_up!
      for mid in moves_at(@level)
        learn_move(mid)
      end
    end
  end

  def evolution_target
    evo = data[:evo]
    return nil if evo == nil
    return evo[1] if @level >= evo[0]
    return nil
  end

  def evolve!(target)
    old = maxhp
    keep_nick = (@nickname != nil)
    @species = target
    @hp += maxhp - old unless fainted?
    @nickname = nil unless keep_nick
  end

  #--------------------------------------------------------------------------
  # 회복
  #--------------------------------------------------------------------------
  def heal_all
    @hp = maxhp
    for m in @moves
      m.pp = m.max_pp
    end
  end

  def heal_hp(amount)
    old = @hp
    @hp = [@hp + amount, maxhp].min
    return @hp - old
  end
end

#==============================================================================
# ■ Game_Party 확장 : 몬스터 파티 / 박스 / 도감 기록 (세이브 파일에 함께 저장됨)
#==============================================================================
class Game_Party
  def monsters;    @monsters    ||= []; return @monsters;    end
  def mon_box;     @mon_box     ||= []; return @mon_box;     end
  def mon_seen;    @mon_seen    ||= []; return @mon_seen;    end
  def mon_caught;  @mon_caught  ||= []; return @mon_caught;  end

  def mon_see(species)
    mon_seen.push(species) unless mon_seen.include?(species)
  end

  def mon_catch(species)
    mon_see(species)
    mon_caught.push(species) unless mon_caught.include?(species)
  end

  # 파티에 넣고, 꽉 차면 박스로. 반환값 :party / :box
  def add_monster(mon)
    mon_catch(mon.species)
    if monsters.size < MonConfig::MAX_PARTY
      monsters.push(mon)
      return :party
    end
    mon_box.push(mon)
    return :box
  end

  def first_able_monster
    for m in monsters
      return m unless m.fainted?
    end
    return nil
  end

  def able_monster_count
    return monsters.select { |m| !m.fainted? }.size
  end
end

#==============================================================================
# ■ Game_Temp 확장 : 장면 호출 예약
#==============================================================================
class Game_Temp
  attr_accessor :mon_call      # [:battle, 옵션] / [:party] / [:pc] / [:starter] / [:dex]
end

#==============================================================================
# ■ Mon : 이벤트의 "스크립트" 명령에서 부르는 짧은 명령어 모음
#------------------------------------------------------------------------------
#  Mon.give(:HWAROONG, 5)           몬스터 주기
#  Mon.wild(:CRIMSON, 40)           야생 전투 (고정 심볼 등)
#  Mon.trainer("소년 민수", [[:JJIKJWI, 4], [:SAEBYEOK, 5]], 120)
#                                    트레이너 전투 (이름, 파티, 상금)
#  Mon.rival([[:HWAROONG, 5]], [[:MULKKOMI, 5]], [[:SSAKDOL, 5]], "라이벌 레이")
#                                    주인공이 고른 스타팅에 따라 상대 파티를 바꿈
#  Mon.heal                         전원 회복 (센터)
#  Mon.party / Mon.pc / Mon.dex / Mon.starter   각 화면 열기
#  Mon.has?(:CRIMSON)               가지고 있는지 (조건 분기 > 스크립트)
#  Mon.count                        파티 마리 수
#  Mon.caught_count                 도감 등록 수
#==============================================================================
module Mon
  def self.give(species, level = 5)
    $game_party.add_monster(Game_Monster.new(species, level))
    return true
  end

  def self.wild(species, level, options = {})
    unless $game_party.first_able_monster
      set_result(2)
      return true
    end
    opt = { :enemies => [Game_Monster.new(species, level)], :wild => true }
    opt[:can_lose] = options[:can_lose] if options.key?(:can_lose)
    opt[:can_escape] = options[:can_escape] if options.key?(:can_escape)
    $game_temp.mon_call = [:battle, opt]
    return true
  end

  # can_lose: true 로 하면 져도 전멸 처리 없이 이벤트가 계속됨 (라이벌 첫 전투 등)
  def self.trainer(name, party, money = 0, can_lose = false)
    unless $game_party.first_able_monster
      set_result(2)
      return true
    end
    enemies = []
    for sp, lv in party
      enemies.push(Game_Monster.new(sp, lv))
    end
    $game_temp.mon_call = [:battle, { :enemies => enemies, :wild => false,
      :trainer => name, :money => money, :can_lose => can_lose }]
    return true
  end

  def self.rival(party1, party2, party3, name = "라이벌", money = 0, can_lose = false)
    # 주인공이 1번(불)을 고르면 라이벌은 물 등, 표는 이벤트 쪽에서 정하세요
    case $game_variables[MonConfig::STARTER_VARIABLE]
    when 1 then party = party1
    when 2 then party = party2
    else        party = party3
    end
    return trainer(name, party, money, can_lose)
  end

  def self.heal
    for m in $game_party.monsters
      m.heal_all
    end
    return true
  end

  def self.party;   $game_temp.mon_call = [:party];   return true; end
  def self.pc;      $game_temp.mon_call = [:pc];      return true; end
  def self.dex;     $game_temp.mon_call = [:dex];     return true; end
  def self.starter; $game_temp.mon_call = [:starter]; return true; end

  def self.has?(species)
    for m in $game_party.monsters + $game_party.mon_box
      return true if m.species == species
    end
    return false
  end

  def self.count;        return $game_party.monsters.size;    end
  def self.caught_count; return $game_party.mon_caught.size;  end

  def self.set_result(code)
    var = MonConfig::RESULT_VARIABLE
    if var > 0
      $game_variables[var] = code
      $game_map.need_refresh = true
    end
  end
end
