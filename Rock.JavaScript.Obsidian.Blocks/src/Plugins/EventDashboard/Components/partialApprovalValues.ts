import { defineComponent } from "vue"
import RockField from "@Obsidian/Controls/rockField.obs"
import RockButton from "@Obsidian/Controls/rockButton.obs"
import RockLabel from "@Obsidian/Controls/rockLabel.obs"
import imageDisplay from "./imageDisplay"

export default defineComponent({
  name: "EventDashboard.Components.Modal.PartialApproval.Values",
  components: {
    "rck-field": RockField,
    "rck-lbl": RockLabel,
    "rck-btn": RockButton,
    "tcc-img": imageDisplay
  },
  props: {
    attribute: Object,
    originalValue: String,
    newValue: String,
    rooms: Array,
    inventory: Array
  },
  setup() {

  },
  data() {
    return {
      isApproved: null
    };
  },
  computed: {
    oVal() {
      return this.getDisplayValue(this.originalValue)
    },
    nVal() {
      return this.getDisplayValue(this.newValue)
    },
    attr() {
      if(this.attribute) {
        let val = this.attribute
        if(val.key == 'SetupImage' && val.configurationValues && val.configurationValues["img_tag_template"]) {
          if(val.configurationValues["img_tag_template"].includes("{{'Global' | Attribute:'InternalApplicationRoot'}}")) {
            val.configurationValues["img_tag_template"] = val.configurationValues["img_tag_template"].replaceAll("{{'Global' | Attribute:'InternalApplicationRoot'}}", "/")
          }
        }
        return val
      }
      return null
    }
  },
  methods: {
    getClassName(isOriginal: boolean) {
      let className = "text-red"
      if(!isOriginal) {
        className = "text-primary hidden-label"
      }
      if(this.isApproved == null) {
        return className
      }
      if(this.isApproved && isOriginal) {
        className += " text-strikethrough"
      }
      if(!this.isApproved && !isOriginal) {
        className += " text-strikethrough"
      }
      return className
    },
    getDisplayValue(value: string | any) {
      if(value?.includes('{') || value?.includes('[')) {
        // JSON Value
        let obj = JSON.parse(value)
        if (Array.isArray(obj)) {
          if(this.attribute?.key == 'OpsInventory') {
            return obj.map(i => {
              let inv = this.inventory?.filter((inv: any) => inv.guid == i.InventoryItem) as any
              let itm = ''
              if(inv && inv.length > 0) {
                itm = inv[0].value
              }
              return `${i.QuantityNeeded} ${(itm ?? i.InventoryItem)}`
            }).join(', ')
          } else if (this.attribute?.key == 'DiscountCodes') {
            let curr = new Intl.NumberFormat('en-US', {
                style: 'currency',
                currency: 'USD',
            });
            return obj.map(i => {
              let amt = i.Amount + i.CodeType
              if(i.CodeType == '$') {
                amt = curr.format(i.Amount)
              }
              return `${i.Code}: ${amt}` + (i.AutoApply == 'True' ? ', Auto-Apply' : '') + (i.MaxUses ? `, ${i.MaxUses} Uses` : '') + (i.EffectiveDateRange ? `, ${i.EffectiveDateRange}` : '')
            }).join('\n')
          } else if (this.attribute?.key == 'AdditionalRegistrationQuestions') {
            return obj.map((q: any) => {
              let data = `${q.QuestionName} (${q.QuestionFieldTypeName})`
              console.log('Data')
              console.log(q)
              if(q.QuestionConfigurationValues) {
                console.log('has config')
                let config = JSON.parse(q.QuestionConfigurationValues)
                console.log(config)
                if(config.defaultValue) {
                  let val = config.defaultValue
                  data += '\n\t'
                  if(val.startsWith('{') || val.startsWith('[')) {
                    val = JSON.parse(config.defaultValue)
                    data += "default: " + val.text
                  } else {
                    data += "default: " + val
                  }
                }
                if(config.configurationValues) {
                  for (const [key, value] of Object.entries(config.configurationValues)) {
                    let val = value as any
                    data += '\n\t'
                    if(key == "values") {
                      console.log('is vals')
                      val = JSON.parse(val)
                      data += `${key}: ${val.map((v: any) => { 
                        if(v.text) {
                          return v.text
                        } 
                        return v
                      }).join(', ')}`
                    } else {
                      data += `${key}: ${value}`
                    }
                  }
                }
              }
              return data
            }).join('\n')
          } else if (this.attribute?.key == 'RoomSetUp') {
            if(value == '[]') {
              return 'None'
            }
            let rooms = Object.groupBy(obj, i => i.Room)
            let result = [] as any[]
            Object.keys(rooms).forEach(key => {
              let rm = this.rooms?.filter((r: any) => r.guid == key) as any
              let space = ''
              if(rm && rm.length > 0) {
                space = rm[0].value
              }
              result.push(space + ': ' + rooms[key].map(su => {
                if(su.NumberofTables == 0 && su.NumberofChairs == 0) {
                  return 'Empty room.'
                } 
                if(su.NumberofTables == 0) {
                  return `${su.NumberofChairs} chairs.`
                }
                return `${su.NumberofTables} ${su.NeedsTablecloths == 'True' ? 'Clothed ' : ''}${su.TypeofTable} Table(s) ${su.NumberofChairs} Chair(s)`
              }).join(', '))
            })
            return result.join('\n')
          } 
        } else if (this.attribute?.key == 'AdditionalSetupImages') {
          if(obj.matrixItems) {
            return obj.matrixItems.map(mi => mi.editValues.Image)
          }
        }
      }
      return value
    }
  },
  watch: {
    isApproved(val) {
      if(val) {
        this.$emit("approved")
      } else {
        this.$emit("denied")
      }
    },
  },
  mounted() {
  },
  template: `
<div class="row" style="display: flex; align-items: center;">
  <div class="col col-xs-10">
    <div class="row" v-if="attribute?.key == 'AdditionalSetupImages'">
      <div class="col col-xs-6">
        <div class="form-group static-control">
          <rck-lbl>{{attribute.name}}</rck-lbl>
          <div :class="getClassName(true)" v-if="!oVal || oVal.length == 0">Empty</div>
          <tcc-img v-else v-for="(img, idx) in oVal" :value="img" :key="'img_' + idx"></tcc-img>
        </div>
      </div>
      <div class="col col-xs-6">
        <div class="form-group static-control hidden-label">
          <rck-lbl class="w-100">{{attribute.name}}</rck-lbl>
          <div :class="getClassName(false)" v-if="!nVal || nVal.length == 0">Empty</div>
          <tcc-img v-else v-for="(img, idx) in nVal" :value="img" :key="'img_' + idx"></tcc-img>
        </div>
      </div>
    </div>
    <div class="row" v-else>
      <div class="col col-xs-6">
        <rck-field
          v-model="oVal"
          :attribute="attr"
          :class="getClassName(true)"
          :showEmptyValue="true"
        ></rck-field>
      </div>
      <div class="col col-xs-6">
        <rck-field
          v-model="nVal"
          :attribute="attr"
          :class="getClassName(false)"
          :showEmptyValue="true"
        ></rck-field>
      </div>
    </div>
  </div>
  <div class="col col-xs-2 d-flex">
    <rck-btn btnType="accent" class="btn-circle mr-2" @click="isApproved = true" :disabled="isApproved == true">
      <i class="fa fa-check"></i>
    </rck-btn>
    <rck-btn btnType="red" class="btn-circle" @click="isApproved = false" :disabled="isApproved == false">
      <i class="fa fa-times"></i>
    </rck-btn>
  </div>
</div>
`
});
